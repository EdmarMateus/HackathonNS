using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using CadeLabs.Api.Seguranca;
using System.Text;
using System.Text.Json;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Services;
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

    // P1f (noite): estações dos pacotes da NOSSA (locais de observação do tipo Estação). As rotas acima são as estações das apólices.

    /// <summary>Estações da NOSSA, filtradas por província e estado (PorValidar, Validado, Suspensa, Fundida).</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("nossa")]
    public async Task<ActionResult<IReadOnlyList<EstacaoNossaResponse>>> ListNossa([FromQuery] Provincia? provincia, [FromQuery] EstadoLocalObservacao? estado,
        [FromServices] IEstacaoNossaService nossa, CancellationToken ct) => Ok(await nossa.ListAsync(provincia, estado, ct));

    /// <summary>Série de chuva da estação (todas as fontes), com a qualidade de cada valor. Por omissão, os últimos 365 dias.</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("{id:guid}/serie")]
    public async Task<ActionResult<IReadOnlyList<ValorSerieNossaResponse>>> Serie(Guid id, [FromQuery] DateOnly? de, [FromQuery] DateOnly? ate,
        [FromServices] IEstacaoNossaService nossa, CancellationToken ct) => Ok(await nossa.SerieAsync(id, de, ate, ct));

    /// <summary>Completude e contagens por qualidade (Suspeito à parte).</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("{id:guid}/qualidade")]
    public async Task<ActionResult<QualidadeEstacaoResponse>> Qualidade(Guid id, [FromQuery] DateOnly? de, [FromQuery] DateOnly? ate,
        [FromServices] IEstacaoNossaService nossa, CancellationToken ct) => Ok(await nossa.QualidadeAsync(id, de, ate, ct));

    /// <summary>
    /// Períodos sem dados válidos da estação (id do local) e, para cada um, a chuva CHIRPS na célula mais próxima — só informação:
    /// a lacuna continua em falta na série usada nos cálculos (fecho dos dados, D6).
    /// </summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("{id:guid}/lacunas")]
    public async Task<ActionResult<LacunasEstacaoResponse>> Lacunas(Guid id, [FromQuery] DateOnly? de, [FromQuery] DateOnly? ate,
        [FromServices] IQualidadeDadosService qualidade, CancellationToken ct) => Ok(await qualidade.LacunasAsync(id, de, ate, ct));

    /// <summary>Validar, suspender ou fundir (com motivo). Só Gestor.</summary>
    [Authorize(Policy = Politicas.PodeConfigurar)]
    [HttpPut("{id:guid}/estado")]
    public async Task<ActionResult<EstacaoNossaResponse>> MudarEstado(Guid id, MudarEstadoEstacaoRequest request,
        [FromServices] IEstacaoNossaService nossa, CancellationToken ct) => Ok(await nossa.MudarEstadoAsync(id, request, ct));
}
