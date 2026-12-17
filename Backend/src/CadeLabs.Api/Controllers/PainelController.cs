using Microsoft.AspNetCore.Authorization;
using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

[Authorize(Policy = Politicas.PodeVerCarteira)]
[ApiController]
[Route("api/v1/painel")]
public class PainelController(IPainelService service) : ControllerBase
{
    /// <summary>
    /// Apólices por estado, últimos eventos, últimas decisões e total calculado vs pago (simulado). A2: e agricultores (com variação a 30
    /// dias), fazendas, apólices activas, prémios emitidos e recebidos, indemnizações pagas e pedidos pendentes, com filtros opcionais.
    /// </summary>
    [HttpGet("resumo")]
    [ResponseCache(Duration = 30, Location = ResponseCacheLocation.Client)]
    public async Task<ActionResult<PainelResumoResponse>> Resumo([FromQuery] string? campanha, [FromQuery] Provincia? provincia,
        [FromQuery] Cultura? cultura, CancellationToken ct) =>
        Ok(await service.GetResumoAsync(new FiltroPainel(campanha, provincia, cultura), ct));

    /// <summary>A2: série mensal dos prémios emitidos e recebidos (1 a 24 meses, por omissão 6) e totais.</summary>
    [HttpGet("evolucao")]
    [ResponseCache(Duration = 30, Location = ResponseCacheLocation.Client)]
    public async Task<ActionResult<EvolucaoPainelResponse>> Evolucao([FromQuery] string? campanha, [FromQuery] Provincia? provincia,
        [FromQuery] Cultura? cultura, CancellationToken ct, [FromQuery] int meses = 6) =>
        Ok(await service.GetEvolucaoAsync(new FiltroPainel(campanha, provincia, cultura), meses, ct));

    /// <summary>A2: as 21 províncias (com zeros) e as culturas, com agricultores, fazendas, área, apólices, capital, prémios,
    /// indemnizações e sinistralidade.</summary>
    [HttpGet("distribuicao")]
    [ResponseCache(Duration = 30, Location = ResponseCacheLocation.Client)]
    public async Task<ActionResult<DistribuicaoPainelResponse>> Distribuicao([FromQuery] string? campanha, [FromQuery] Provincia? provincia,
        [FromQuery] Cultura? cultura, CancellationToken ct) =>
        Ok(await service.GetDistribuicaoAsync(new FiltroPainel(campanha, provincia, cultura), ct));

    /// <summary>Indicadores da carteira, sinistros, clima e casos (opcionalmente de uma província). Inclui as fórmulas.</summary>
    [HttpGet("indicadores")]
    public async Task<ActionResult<IndicadoresResponse>> Indicadores([FromQuery] Provincia? provincia, CancellationToken ct) =>
        Ok(await service.GetIndicadoresAsync(provincia, ct));
}
