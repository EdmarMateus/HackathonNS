using System.Text;
using CadeLabs.Api.Infra;
using CadeLabs.Api.Seguranca;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Trabalhos;
using CadeLabs.Application.Volume;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Net.Http.Headers;

namespace CadeLabs.Api.Controllers;

/// <summary>Trabalhos em segundo plano, importação em massa, exportação e consultas pré-calculadas (P1e).</summary>
[ApiController]
[Route("api/v1")]
public class VolumeController(ITrabalhoService trabalhos, IImportacaoMassaService importacao, IConsultasVolumeService consultas,
    OpcoesUploads opcoesUploads) : ControllerBase
{
    /// <summary>Estado de um trabalho: percentagem, mensagens e, se ainda não terminou, o cabeçalho Retry-After (segundos).</summary>
    [Authorize(Policy = Politicas.PodeCarregarDados)]
    [HttpGet("trabalhos/{id:guid}")]
    public async Task<ActionResult<TrabalhoResponse>> Trabalho(Guid id, CancellationToken ct)
    {
        var t = await trabalhos.GetAsync(id, ct);
        if (t.RetryAfterSegundos is { } s) Response.Headers.RetryAfter = s.ToString();
        return Ok(t);
    }

    /// <summary>Trabalhos, mais recentes primeiro, por páginas (?cursor= da página anterior, ?limite=, ?estado=).</summary>
    [Authorize(Policy = Politicas.PodeCarregarDados)]
    [HttpGet("trabalhos")]
    public async Task<ActionResult<PaginaResponse<TrabalhoResponse>>> Trabalhos([FromQuery] EstadoTrabalho? estado, [FromQuery] string? cursor,
        [FromQuery] int? limite, CancellationToken ct) => Ok(await trabalhos.ListAsync(estado, cursor, limite, ct));

    /// <summary>Cancela um trabalho Pendente; um trabalho EmCurso pára no próximo ponto de progresso. Audita.</summary>
    [Authorize(Policy = Politicas.PodeCarregarDados)]
    [HttpPost("trabalhos/{id:guid}/cancelar")]
    public async Task<ActionResult<TrabalhoResponse>> Cancelar(Guid id, [FromQuery] string? motivo, CancellationToken ct) =>
        Ok(await trabalhos.CancelarAsync(id, motivo, ct));

    /// <summary>Pede o recálculo das pêntadas (que depois recalcula a climatologia) de uma fonte e/ou local, ou de tudo.</summary>
    [HttpPost("trabalhos/recalcular-pentadas")]
    [Authorize(Policy = Politicas.PodeCarregarDados)]
    public async Task<ActionResult<TrabalhoResponse>> RecalcularPentadas([FromQuery] Guid? fonteId, [FromQuery] Guid? localId, CancellationToken ct)
    {
        var (t, _) = await trabalhos.EnfileirarAsync(TipoTrabalho.RecalcularPentadas, new EntradaRecalculo(fonteId, localId), null, ct);
        return Aceite(t);
    }

    /// <summary>
    /// Importação em massa do CSV canónico observacao_v1 (ou de um zip de CSV canónicos), em multipart "ficheiro" ou no corpo.
    /// Guarda o ficheiro com hash, em quarentena, e devolve logo 202 com o trabalho (Location: /api/v1/trabalhos/{id}).
    /// ?usoPermitido=Livre|Restrito (por defeito Restrito: não sai em exportações). Xlsx: passe primeiro pelo extractor Python.
    /// </summary>
    [CadeLabs.Api.Importacao.ImportacaoEmMassa]
    [HttpPost("observacoes/importar-massa")]
    [Authorize(Policy = Politicas.PodeCarregarDados)]
    [EnableRateLimiting(Politicas.LimiteUploads)]
    [DisableRequestSizeLimit] // o limite é OpcoesUploads.MaxBytes, aplicado enquanto se lê
    [SemBindingDeFormulario]  // o multipart lê-se em streaming na acção, nunca inteiro antes dela
    public async Task<ActionResult<ImportacaoRecebidaResponse>> ImportarMassa([FromQuery] UsoPermitido? usoPermitido, [FromQuery] string? nome,
        CancellationToken ct)
    {
        if (HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } limite)
            limite.MaxRequestBodySize = opcoesUploads.MaxBytes + 1024 * 1024;
        var (nomeLido, corpo) = await UploadHttp.AbrirAsync(Request, ct);
        var r = await importacao.ReceberAsync(corpo, nome ?? nomeLido, usoPermitido, ct);
        Response.Headers.Location = $"/api/v1/trabalhos/{r.Trabalho.Id}";
        if (r.Trabalho.RetryAfterSegundos is { } s) Response.Headers.RetryAfter = s.ToString();
        return StatusCode(StatusCodes.Status202Accepted, r);
    }

    /// <summary>Muda o uso permitido de um ficheiro recebido (licença). Restrito não sai em exportações. Audita com o motivo.</summary>
    [HttpPut("ficheiros/{hash}/uso")]
    [Authorize(Policy = Politicas.PodeCarregarDados)]
    public async Task<IActionResult> AlterarUso(string hash, [FromQuery] UsoPermitido usoPermitido, [FromQuery] string? motivo, CancellationToken ct)
    {
        var mudou = await importacao.AlterarUsoAsync(hash, usoPermitido, motivo, ct);
        return Ok(new { hash, usoPermitido, mudou });
    }

    /// <summary>
    /// Exporta observações em CSV (streaming), sem as de ficheiros de uso Restrito e com as células que começam por
    /// =, +, - ou @ neutralizadas. Audita quem exportou e quantas ficaram de fora.
    /// </summary>
    [HttpGet("observacoes/exportar")]
    [Authorize(Policy = Politicas.PodeCarregarDados)]
    [EnableRateLimiting(Politicas.LimiteUploads)]
    public async Task Exportar([FromQuery] Guid? fonteId, [FromQuery] Guid? localId, [FromQuery] DateOnly inicio, [FromQuery] DateOnly fim,
        CancellationToken ct)
    {
        var restritas = await consultas.AuditarExportacaoAsync(fonteId, localId, inicio, fim, ct);
        Response.ContentType = "text/csv; charset=utf-8";
        Response.Headers.ContentDisposition = $"attachment; filename=\"observacoes-{inicio:yyyyMMdd}-{fim:yyyyMMdd}.csv\"";
        Response.Headers["X-Observacoes-Restritas-Excluidas"] = restritas.ToString();
        await using var escritor = new StreamWriter(Response.Body, new UTF8Encoding(false), 65536);
        await foreach (var linha in consultas.ExportarCsvAsync(fonteId, localId, inicio, fim, ct))
            await escritor.WriteAsync(linha + "\r\n");
        await escritor.FlushAsync(ct);
    }

    /// <summary>Acumulado de uma janela (inicio..fim, incluídos) de um local, por fonte (?fonteId= se houver várias).</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("locais-observacao/{id:guid}/acumulado")]
    public async Task<ActionResult<AcumuladoJanelaResponse>> Acumulado(Guid id, [FromQuery] Guid? fonteId, [FromQuery] DateOnly inicio,
        [FromQuery] DateOnly fim, CancellationToken ct) => Ok(await consultas.AcumuladoAsync(id, fonteId, inicio, fim, ct));

    /// <summary>Climatologia por pêntada do ano (média e percentis da normal), pré-calculada por trabalho.</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("locais-observacao/{id:guid}/climatologia")]
    public async Task<ActionResult<IReadOnlyList<ClimatologiaResponse>>> Climatologia(Guid id, [FromQuery] Guid? fonteId, CancellationToken ct) =>
        Ok(await consultas.ClimatologiaAsync(id, fonteId, ct));

    /// <summary>Mapa: acumulado de cada local de uma fonte na janela. Cache curta + ETag (304 se não mudou).</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("mapa/locais")]
    [CacheCurta(IVersoesRecursos.Mapa)]
    public async Task<ActionResult<MapaResponse>> Mapa([FromQuery] Guid fonteId, [FromQuery] DateOnly inicio, [FromQuery] DateOnly fim,
        CancellationToken ct) => Ok(await consultas.MapaAsync(fonteId, inicio, fim, ct));

    private ObjectResult Aceite(TrabalhoResponse t)
    {
        Response.Headers.Location = $"/api/v1/trabalhos/{t.Id}";
        if (t.RetryAfterSegundos is { } s) Response.Headers.RetryAfter = s.ToString();
        return StatusCode(StatusCodes.Status202Accepted, t);
    }
}

/// <summary>Impede o MVC de ler o formulário inteiro (para memória/disco) antes da acção.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class SemBindingDeFormularioAttribute : Attribute, Microsoft.AspNetCore.Mvc.Filters.IResourceFilter
{
    public void OnResourceExecuting(Microsoft.AspNetCore.Mvc.Filters.ResourceExecutingContext context)
    {
        context.ValueProviderFactories.RemoveType<Microsoft.AspNetCore.Mvc.ModelBinding.FormValueProviderFactory>();
        context.ValueProviderFactories.RemoveType<Microsoft.AspNetCore.Mvc.ModelBinding.FormFileValueProviderFactory>();
        context.ValueProviderFactories.RemoveType<Microsoft.AspNetCore.Mvc.ModelBinding.JQueryFormValueProviderFactory>();
    }

    public void OnResourceExecuted(Microsoft.AspNetCore.Mvc.Filters.ResourceExecutedContext context) { }
}

/// <summary>Leitura de uploads em streaming (sem passar o ficheiro para memória nem para o disco do formulário).</summary>
public static class UploadHttp
{
    public static async Task<(string Nome, Stream Corpo)> AbrirAsync(HttpRequest request, CancellationToken ct)
    {
        if (request.ContentType is { } ct0 && ct0.StartsWith("multipart/", StringComparison.OrdinalIgnoreCase))
        {
            var fronteira = HeaderUtilities.RemoveQuotes(MediaTypeHeaderValue.Parse(ct0).Boundary).Value;
            if (string.IsNullOrEmpty(fronteira)) throw new ValidacaoException("MULTIPART_INVALIDO", "ficheiro", "Multipart sem boundary.");
            var leitor = new MultipartReader(fronteira, request.Body);
            while (await leitor.ReadNextSectionAsync(ct) is { } seccao)
                if (ContentDispositionHeaderValue.TryParse(seccao.ContentDisposition, out var cd) && cd.IsFileDisposition())
                    return (cd.FileNameStar.Value ?? cd.FileName.Value ?? "ficheiro", seccao.Body);
            throw new ValidacaoException("FICHEIRO_EM_FALTA", "ficheiro", "Envie o ficheiro no campo \"ficheiro\".");
        }
        return ("upload", request.Body);
    }
}
