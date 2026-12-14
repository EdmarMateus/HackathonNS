using Microsoft.AspNetCore.Authorization;
using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

[Authorize(Policy = Politicas.PodeVerCarteira)]
[ApiController]
[Route("api/v1/painel")]
public class PainelController(IPainelService service) : ControllerBase
{
    /// <summary>Apólices por estado, últimos eventos, últimas decisões e total calculado vs pago (simulado).</summary>
    [HttpGet("resumo")]
    public async Task<ActionResult<PainelResumoResponse>> Resumo(CancellationToken ct) =>
        Ok(await service.GetResumoAsync(ct));

    /// <summary>Indicadores da carteira, sinistros, clima e casos (opcionalmente de uma província). Inclui as fórmulas.</summary>
    [HttpGet("indicadores")]
    public async Task<ActionResult<IndicadoresResponse>> Indicadores([FromQuery] Domain.Enums.Provincia? provincia, CancellationToken ct) =>
        Ok(await service.GetIndicadoresAsync(provincia, ct));
}
