using CadeLabs.Application.Demo;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

/// <summary>Cenários de demonstração. Os dados criados têm o agricultor com nome "[DEMO] ...".</summary>
[ApiController]
[Route("api/v1/demo")]
public class DemoController(IDemoService service) : ControllerBase
{
    /// <summary>
    /// A: apólice activa que vai ter indemnização. B: apólice activa sem indemnização.
    /// B2: pedido recusado (variante=CulturaSemProduto ou ForaDoPrazo). Criar A ou B apaga o outro (partilham estação e datas).
    /// </summary>
    [HttpPost("cenarios/{cenario}")]
    public async Task<ActionResult<DemoCenarioResponse>> CriarCenario(
        CenarioDemo cenario, [FromQuery] VarianteRecusa? variante, CancellationToken ct) =>
        Ok(await service.CriarCenarioAsync(cenario, variante, ct));

    /// <summary>Envia a chuva da floração: os próximos <paramref name="dias"/> (por omissão 1) ou todos até <paramref name="ateDia"/>. Idempotente.</summary>
    [HttpPost("apolices/{id:guid}/avancar")]
    public async Task<ActionResult<DemoAvancarResponse>> Avancar(
        Guid id, [FromQuery] int? dias, [FromQuery] int? ateDia, CancellationToken ct) =>
        Ok(await service.AvancarAsync(id, dias, ateDia, ct));

    /// <summary>Apaga os agricultores "[DEMO]" e tudo o que depende deles.</summary>
    [HttpDelete]
    public async Task<ActionResult<DemoRemocaoResponse>> Remover(CancellationToken ct) =>
        Ok(await service.RemoverAsync(ct));
}
