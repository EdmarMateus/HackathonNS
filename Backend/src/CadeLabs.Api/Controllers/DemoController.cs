using Microsoft.AspNetCore.Authorization;
using CadeLabs.Api.Seguranca;
using CadeLabs.Application.Demo;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

/// <summary>Cenários de demonstração. Tudo o que criam fica num agricultor "[DEMO] ...".</summary>
[Authorize(Policy = Politicas.PodeConfigurar)]
[ApiController]
[Route("api/v1/demo")]
public class DemoController(IDemoService service) : ControllerBase
{
    /// <summary>Apólices [DEMO] nas 3 províncias do piloto: com seca, com excesso, sem evento e por começar. Apaga e recria.</summary>
    [HttpPost("carteira")]
    public async Task<ActionResult<DemoCarteiraResponse>> Carteira(CancellationToken ct) =>
        Ok(await service.CriarCarteiraAsync(ct));

    /// <summary>Apaga os agricultores "[DEMO]" e tudo o que depende deles.</summary>
    [HttpDelete]
    public async Task<ActionResult<DemoRemocaoResponse>> Remover(CancellationToken ct) =>
        Ok(await service.RemoverAsync(ct));

    /// <summary>Fluxo novo de ponta a ponta (T6): seca e excessochuva (pagas), divergencia (em revisão), semactivacao, eventoduplicado ou falhadedados.</summary>
    [HttpPost("fluxo/{cenario}")]
    public async Task<ActionResult<DemoFluxoResponse>> Fluxo(CenarioFluxo cenario, [FromServices] IDemoFluxoService fluxo, CancellationToken ct) =>
        Ok(await fluxo.CorrerAsync(cenario, ct));
}
