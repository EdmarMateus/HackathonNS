using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

[ApiController]
[Route("api/v1/observacoes")]
public class ObservacoesController(IObservacaoService service) : ControllerBase
{
    /// <summary>
    /// Importa observações no contrato observacao_v1: JSON { "contrato": "observacao_v1", "observacoes": [...] } (application/json)
    /// ou CSV com o cabeçalho do contrato (multipart/form-data no campo "ficheiro", ou text/csv no corpo).
    /// Cada observação é validada contra Backend/docs/contratos/observacao_v1.json. Repetir não duplica; milimetros null fica em falta.
    /// </summary>
    [Authorize(Policy = Politicas.PodeCarregarDados)]
    [EnableRateLimiting(Politicas.LimiteUploads)]
    [HttpPost("importar")]
    [Consumes("multipart/form-data", "text/csv", "text/plain", "application/json")]
    [RequestSizeLimit(20 * 1024 * 1024)]
    public async Task<ActionResult<IngestaoObservacoesResponse>> Importar(CancellationToken ct)
    {
        var (nome, conteudo) = await LerCorpoAsync(Request, ct);
        return Ok(await service.ImportarAsync(nome, conteudo, ct));
    }

    /// <summary>Ficheiro do pedido: campo "ficheiro" de um multipart ou o corpo inteiro.</summary>
    internal static async Task<(string Nome, byte[] Conteudo)> LerCorpoAsync(HttpRequest request, CancellationToken ct)
    {
        var opcoes = request.HttpContext.RequestServices.GetRequiredService<CadeLabs.Application.Configuracao.OpcoesUploads>();
        using var ms = new MemoryStream();
        string nome;
        if (request.HasFormContentType)
        {
            var form = await request.ReadFormAsync(ct);
            var ficheiro = form.Files.GetFile("ficheiro") ?? form.Files.FirstOrDefault()
                ?? throw new ValidacaoException("FICHEIRO_EM_FALTA", "ficheiro", "Envie o ficheiro no campo \"ficheiro\".");
            if (ficheiro.Length > opcoes.MaxBytes)
                throw new ValidacaoException("FICHEIRO_GRANDE_DEMAIS", "ficheiro", $"O ficheiro passa o máximo de {opcoes.MaxBytes} bytes.");
            await ficheiro.CopyToAsync(ms, ct);
            nome = ficheiro.FileName;
        }
        else
        {
            await request.Body.CopyToAsync(ms, ct);
            var json = request.ContentType?.Contains("json", StringComparison.OrdinalIgnoreCase) == true;
            nome = json ? "observacoes.json" : "observacoes.csv";
        }
        // Verificação pelo conteúdo, não pela extensão: estes endpoints só lêem texto (CSV, JSON, GeoJSON).
        var tipo = CadeLabs.Application.Uploads.VerificacaoUpload.Detectar(ms.GetBuffer().AsSpan(0, (int)Math.Min(ms.Length, 4096)),
            () => ZipEXlsx(ms));
        if (tipo is CadeLabs.Application.Uploads.TipoConteudo.Binario or CadeLabs.Application.Uploads.TipoConteudo.Zip
            or CadeLabs.Application.Uploads.TipoConteudo.Xlsx)
            CadeLabs.Application.Uploads.VerificacaoUpload.Exigir(tipo, CadeLabs.Application.Uploads.TipoConteudo.Csv,
                CadeLabs.Application.Uploads.TipoConteudo.Json, CadeLabs.Application.Uploads.TipoConteudo.GeoJson);
        return (CadeLabs.Application.Uploads.VerificacaoUpload.NomeSeguro(nome, opcoes.MaxComprimentoNome), ms.ToArray());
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

    /// <summary>Observações de um local entre inicio e fim (AAAA-MM-DD, máximo 366 dias), de todas as fontes.</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ObservacaoPrecipitacaoResponse>>> List(
        [FromQuery] Guid? localId, [FromQuery] DateOnly? inicio, [FromQuery] DateOnly? fim, CancellationToken ct)
    {
        var erros = new Dictionary<string, string[]>();
        if (localId is null) erros["localId"] = ["CAMPO_OBRIGATORIO: Indique o localId."];
        if (inicio is null) erros["inicio"] = ["CAMPO_OBRIGATORIO: Indique o início (AAAA-MM-DD)."];
        if (fim is null) erros["fim"] = ["CAMPO_OBRIGATORIO: Indique o fim (AAAA-MM-DD)."];
        if (erros.Count > 0) throw new ValidacaoException("PARAMETROS_EM_FALTA", "Faltam parâmetros.", erros);
        return Ok(await service.ListAsync(localId!.Value, inicio!.Value, fim!.Value, ct));
    }
}
