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
    /// <summary>
    /// a: apólice activa que vai ter indemnização (seca). b: apólice activa sem indemnização (chuva normal).
    /// b2: pedido recusado (variante=CulturaSemProduto, por omissão, ou ForaDoPrazo).
    /// c: floração com só 20 de 30 dias de chuva → avaliação suspensa por dados insuficientes + processo.
    /// Apaga e recria o cenário; a e b partilham estação e datas, por isso criar um apaga o outro.
    /// </summary>
    [HttpPost("cenarios/{cenario}")]
    public async Task<ActionResult<DemoCenarioResponse>> CriarCenario(
        CenarioDemo cenario, [FromQuery] VarianteRecusa? variante, CancellationToken ct) =>
        Ok(await service.CriarCenarioAsync(cenario, variante, ct));

    /// <summary>Envia o próximo bloco de 10 dias de chuva da floração (a ou b). Ao 3.º bloco a fase fecha e há decisão.</summary>
    [HttpPost("cenarios/{cenario}/avancar")]
    public async Task<ActionResult<DemoAvancarResponse>> Avancar(CenarioDemo cenario, CancellationToken ct) =>
        Ok(await service.AvancarAsync(cenario, ct));

    /// <summary>≈12 apólices [DEMO] em Huíla, Huambo, Benguela, Cuanza Sul e Malanje, com estados e chuvas variados
    /// (2 com indemnização, 1 acima do limite do produto, 1 recusada). Apaga e recria.</summary>
    [HttpPost("carteira")]
    public async Task<ActionResult<DemoCarteiraResponse>> Carteira(CancellationToken ct) =>
        Ok(await service.CriarCarteiraAsync(ct));

    /// <summary>Apaga os agricultores "[DEMO]" e tudo o que depende deles.</summary>
    [HttpDelete]
    public async Task<ActionResult<DemoRemocaoResponse>> Remover(CancellationToken ct) =>
        Ok(await service.RemoverAsync(ct));

    /// <summary>Fluxo novo de ponta a ponta (T6): seca (paga), excessochuva (produto de excesso, pago) ou divergencia (em revisão).</summary>
    [HttpPost("fluxo/{cenario}")]
    public async Task<ActionResult<DemoFluxoResponse>> Fluxo(CenarioFluxo cenario, [FromServices] IDemoFluxoService fluxo, CancellationToken ct) =>
        Ok(await fluxo.CorrerAsync(cenario, ct));
}
