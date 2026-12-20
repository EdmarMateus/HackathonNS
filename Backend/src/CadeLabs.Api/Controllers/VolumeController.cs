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

/// <summary>Trabalhos em segundo plano, exportação e consultas pré-calculadas (P1e).</summary>
[ApiController]
[Route("api/v1")]
public class VolumeController(ITrabalhoService trabalhos, IConsultasVolumeService consultas) : ControllerBase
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
