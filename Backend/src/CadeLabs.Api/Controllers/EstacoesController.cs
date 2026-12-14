using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using CadeLabs.Api.Seguranca;
using System.Text;
using System.Text.Json;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

[ApiController]
[Route("api/v1/estacoes")]
public class EstacoesController(IEstacaoService service) : ControllerBase
{
    /// <summary>Estações e células da grelha. Filtros: ?provincia=Huila&amp;tipo=ESTACAO|CHIRPS_GRADE.</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EstacaoResponse>>> List([FromQuery] Provincia? provincia, [FromQuery] string? tipo, CancellationToken ct) =>
        Ok(await service.ListAsync(provincia, tipo, ct));

    /// <summary>Leituras diárias de chuva (mm) entre de e ate (AAAA-MM-DD). Por omissão, os últimos 60 dias.</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("{id:guid}/observacoes")]
    public async Task<ActionResult<IReadOnlyList<LeituraResponse>>> Observacoes(
        Guid id, [FromQuery] DateOnly? de, [FromQuery] DateOnly? ate, CancellationToken ct) =>
        Ok(await service.ListObservacoesAsync(id, de, ate, ct));

    /// <summary>
    /// Importa a lista real de estações (NOSSA/INAMET). Corpo text/csv com o cabeçalho de docs/estacoes-template.csv,
    /// ou JSON { "csv": "..." }. Upsert pelo código.
    /// </summary>
    [Authorize(Policy = Politicas.PodeCarregarDados)]
    [EnableRateLimiting(Politicas.LimiteUploads)]
    [HttpPost("importar")]
    [Consumes("text/csv", "text/plain", "application/json")]
    public async Task<ActionResult<ImportacaoEstacoesResponse>> Importar(CancellationToken ct)
    {
        using var leitor = new StreamReader(Request.Body, Encoding.UTF8);
        var corpo = await leitor.ReadToEndAsync(ct);
        if (Request.ContentType?.Contains("json", StringComparison.OrdinalIgnoreCase) == true)
        {
            try { corpo = JsonDocument.Parse(corpo).RootElement.GetProperty("csv").GetString() ?? ""; }
            catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException)
            { throw new DomainException("Envie { \"csv\": \"codigo,nome,provincia,latitude,longitude,fonte\\n...\" } ou o CSV com Content-Type text/csv."); }
        }
        return Ok(await service.ImportarCsvAsync(corpo, ct));
    }
}
