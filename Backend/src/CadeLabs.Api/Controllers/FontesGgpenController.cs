using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Services;
using CadeLabs.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

/// <summary>Dados geoespaciais do GGPEN (fecho dos dados, D8): NDVI e áreas agrícolas. O alerta de seca continua em /eventos/ggpen/alerta.</summary>
[ApiController]
[Route("api/v1/fontes/ggpen")]
public class FontesGgpenController(IGeoespacialService service) : ControllerBase
{
    /// <summary>Índices de vegetação (NDVI) com data, resolução e zona (província ou parcela). Idempotente por idExterno. Só evidência.</summary>
    [Authorize(Policy = Politicas.PodeCarregarDados)]
    [HttpPost("indices")]
    public async Task<ActionResult<RecepcaoGgpenResponse>> Indices(IndicesVegetacaoRequest request, CancellationToken ct) =>
        Ok(await service.RegistarIndicesAsync(request, ct));

    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("indices")]
    public async Task<ActionResult<IReadOnlyList<IndiceVegetacaoResponse>>> ListIndices([FromQuery] Guid? parcelaId, [FromQuery] Provincia? provincia,
        [FromQuery] DateOnly? de, [FromQuery] DateOnly? ate, CancellationToken ct) => Ok(await service.IndicesAsync(parcelaId, provincia, de, ate, ct));

    /// <summary>Áreas agrícolas e uso do solo por zona. Uma lavra fora delas dá o aviso PARCELA_FORA_DE_AREA_AGRICOLA na cotação (não bloqueia).</summary>
    [Authorize(Policy = Politicas.PodeCarregarDados)]
    [HttpPost("areas-agricolas")]
    public async Task<ActionResult<RecepcaoGgpenResponse>> Areas(AreasAgricolasRequest request, CancellationToken ct) =>
        Ok(await service.RegistarAreasAsync(request, ct));

    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("areas-agricolas")]
    public async Task<ActionResult<IReadOnlyList<AreaAgricolaResponse>>> ListAreas([FromQuery] Provincia? provincia, CancellationToken ct) =>
        Ok(await service.AreasAsync(provincia, ct));
}
