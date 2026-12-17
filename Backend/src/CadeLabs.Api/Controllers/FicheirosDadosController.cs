using CadeLabs.Api.Seguranca;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Services;
using CadeLabs.Application.Uploads;
using CadeLabs.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CadeLabs.Api.Controllers;

/// <summary>
/// Importação de um ficheiro de cada vez (formulário do painel, F2): fonte, província, município e o ficheiro. Devolve a prévia;
/// depois POST /api/v1/lotes/{loteId}/aceitar ou /rejeitar.
/// </summary>
[ApiController]
[Route("api/v1/ficheiros-dados")]
public class FicheirosDadosController(IImportacaoFicheiroService service, OpcoesImportacao opcoes, OpcoesUploads uploads) : ControllerBase
{
    /// <summary>
    /// Limite do pedido e do formulário: o valor por omissão de Importacao:MaxTamanhoMb (5 MB) mais 64 KB para os campos e as
    /// fronteiras do multipart. Fixo nos atributos para nunca subir além disso; o service aplica o valor configurado (igual ou menor).
    /// </summary>
    public const long LimitePedido = 5L * 1024 * 1024 + 64 * 1024;

    /// <summary>
    /// multipart/form-data com os campos fonteId, provincia, municipio, mapeamentoId (opcional), latitude e longitude (opcionais),
    /// licenca (Restrito por omissão) e um só ficheiro no campo "ficheiro". Mais de um ficheiro: 400 FICHEIRO_UNICO.
    /// Acima de Importacao:MaxTamanhoMb ou Importacao:MaxLinhas: 413 FICHEIRO_DEMASIADO_GRANDE. Colunas desconhecidas: 422 FORMATO_NAO_RECONHECIDO.
    /// </summary>
    [Authorize(Policy = Politicas.PodeCarregarDados)]
    [EnableRateLimiting(Politicas.LimiteUploads)]
    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(LimitePedido)]
    [RequestFormLimits(MultipartBodyLengthLimit = LimitePedido, ValueCountLimit = 32, ValueLengthLimit = 1024)]
    [ProducesResponseType<PreviaFicheiroDadosResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PreviaFicheiroDadosResponse>> Previa(CancellationToken ct)
    {
        if (!Request.HasFormContentType)
            throw new ValidacaoException("FICHEIRO_EM_FALTA", "ficheiro", "Envie o formulário em multipart/form-data, com o ficheiro no campo \"ficheiro\".");
        IFormCollection form;
        try { form = await Request.ReadFormAsync(ct); }
        catch (Exception e) when (e is InvalidDataException or BadHttpRequestException)
        {
            throw new PedidoDemasiadoGrandeException(ImportacaoFicheiroService.FicheiroDemasiadoGrande,
                $"O pedido passa o limite de {opcoes.MaxTamanhoMb} MB. Envie um ficheiro de cada vez: uma estação, uma província.",
                new Dictionary<string, string[]> { ["ficheiro"] = [e.Message] });
        }
        if (form.Files.Count == 0)
            throw new ValidacaoException("FICHEIRO_EM_FALTA", "ficheiro", "Envie o ficheiro no campo \"ficheiro\".");
        if (form.Files.Count > 1)
            throw new ValidacaoException(ImportacaoFicheiroService.FicheiroUnico, "ficheiro",
                $"Envie um só ficheiro por pedido (recebidos {form.Files.Count}). A NOSSA entrega um ficheiro de cada vez: uma estação, uma província.");
        var ficheiro = form.Files[0];
        if (ficheiro.Length > opcoes.MaxBytes)
            throw new PedidoDemasiadoGrandeException(ImportacaoFicheiroService.FicheiroDemasiadoGrande,
                $"O ficheiro passa o limite de {opcoes.MaxTamanhoMb} MB. Envie um ficheiro de cada vez: uma estação, uma província.",
                new Dictionary<string, string[]> { ["ficheiro"] = [$"{ficheiro.Length} bytes."] });

        using var ms = new MemoryStream();
        await ficheiro.CopyToAsync(ms, ct);
        // Defesas de upload que já existiam: pelo conteúdo, nunca pela extensão (binários, zip e xlsx recusados).
        var tipo = VerificacaoUpload.Detectar(ms.GetBuffer().AsSpan(0, (int)Math.Min(ms.Length, 4096)), () => ZipEXlsx(ms));
        VerificacaoUpload.Exigir(tipo, TipoConteudo.Csv);

        double? Num(string campo) => double.TryParse(form[campo].ToString().Replace(',', '.'), System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : null;
        Guid? Id(string campo) => Guid.TryParse(form[campo].ToString(), out var g) ? g : null;
        if (form.ContainsKey("latitude") && form["latitude"].ToString().Length > 0 && Num("latitude") is null)
            throw new ValidacaoException("COORDENADAS_INVALIDAS", "latitude", "A latitude tem de ser um número (ex.: -14.95).");
        if (form.ContainsKey("longitude") && form["longitude"].ToString().Length > 0 && Num("longitude") is null)
            throw new ValidacaoException("COORDENADAS_INVALIDAS", "longitude", "A longitude tem de ser um número (ex.: 13.55).");
        var pedido = new FicheiroDadosRequest(Id("fonteId"), form["provincia"].ToString(), form["municipio"].ToString(), Id("mapeamentoId"),
            Num("latitude"), Num("longitude"), form["licenca"].ToString());
        return Ok(await service.PreviaAsync(pedido, VerificacaoUpload.NomeSeguro(ficheiro.FileName, uploads.MaxComprimentoNome), ms.ToArray(), ct));
    }

    private static bool ZipEXlsx(MemoryStream ms)
    {
        try
        {
            ms.Position = 0;
            using var z = new System.IO.Compression.ZipArchive(ms, System.IO.Compression.ZipArchiveMode.Read, leaveOpen: true);
            return z.Entries.Any(e => e.FullName == "[Content_Types].xml") && z.Entries.Any(e => e.FullName.StartsWith("xl/", StringComparison.Ordinal));
        }
        catch (InvalidDataException) { return false; }
    }
}
