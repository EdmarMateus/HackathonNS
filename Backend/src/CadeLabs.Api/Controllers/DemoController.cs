using Microsoft.AspNetCore.Authorization;
using CadeLabs.Api.Seguranca;
using CadeLabs.Application.Demo;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

/// <summary>
/// Demonstração: só o Gestor e só com DEMO_ENABLED=true. A carteira e os fluxos criam agricultores "[DEMO] …"; a sessão cria apólices DEMO-…
/// em parcelas marcadas, com chuva da fonte DEMO.
/// </summary>
[Authorize(Policy = Politicas.PodeConfigurar)]
[TypeFilter(typeof(DemoActivoFilter))]
[ApiController]
[Route("api/v1/demo")]
public class DemoController(IDemoService service) : ControllerBase
{
    /// <summary>Apólices [DEMO] nas províncias do piloto com culturas à venda (Huíla e Cuanza-Sul): com seca, com excesso, sem evento e por começar. Apaga e recria.</summary>
    [HttpPost("carteira")]
    public async Task<ActionResult<DemoCarteiraResponse>> Carteira(CancellationToken ct) =>
        Ok(await service.CriarCarteiraAsync(ct));

    /// <summary>Apaga os agricultores "[DEMO]" e tudo o que depende deles.</summary>
    [HttpDelete]
    public async Task<ActionResult<DemoRemocaoResponse>> Remover(CancellationToken ct) =>
        Ok(await service.RemoverAsync(ct));

    /// <summary>Fluxo novo de ponta a ponta (T6): seca e excessochuva (pagas), divergencia (em revisão), semactivacao, eventoduplicado, falhadedados ou prejuizoanalisemanual (reclamação decidida pelo Operador).</summary>
    [HttpPost("fluxo/{cenario}")]
    public async Task<ActionResult<DemoFluxoResponse>> Fluxo(CenarioFluxo cenario, [FromServices] IDemoFluxoService fluxo, CancellationToken ct) =>
        Ok(await fluxo.CorrerAsync(cenario, ct));

    /// <summary>Parcelas marcadas, cenários de chuva e apólices DEMO com o seu estado.</summary>
    [HttpGet("sessao")]
    public async Task<ActionResult<DemoSessaoResponse>> Sessao([FromServices] IDemoSessaoService sessao, CancellationToken ct) => Ok(await sessao.ObterAsync(ct));

    /// <summary>Repõe a demonstração: apaga só as apólices e propostas DEMO, o que depende delas, os eventos da demonstração nas apólices reais e a chuva injectada.</summary>
    [HttpDelete("sessao")]
    public async Task<ActionResult<DemoReporResponse>> Repor([FromServices] IDemoSessaoService sessao, CancellationToken ct) => Ok(await sessao.ReporAsync(ct));

    /// <summary>Apólice DEMO da campanha actual numa parcela marcada. Pode passar a janela de vendas; fica na auditoria.</summary>
    [HttpPost("sessao/parcelas/{parcelaId:guid}/apolice")]
    public async Task<ActionResult<DemoApoliceResponse>> CriarApolice(Guid parcelaId, [FromServices] IDemoSessaoService sessao, CancellationToken ct) =>
        Ok(await sessao.CriarApoliceAsync(parcelaId, ct));

    /// <summary>Injecta a chuva do período (fonte DEMO), com a distribuição diária da climatologia da estação.</summary>
    [HttpPost("sessao/apolices/{id:guid}/chuva/{cenario}")]
    public async Task<ActionResult<DemoApoliceResponse>> Injectar(Guid id, CenarioChuva cenario, [FromServices] IDemoSessaoService sessao, CancellationToken ct) =>
        Ok(await sessao.InjectarAsync(id, cenario, ct));

    /// <summary>Avança o relógio para o fim do período mais a consolidação e corre o motor A.5 a A.7.</summary>
    [HttpPost("sessao/apolices/{id:guid}/avancar")]
    public async Task<ActionResult<DemoApoliceResponse>> Avancar(Guid id, [FromServices] IDemoSessaoService sessao, CancellationToken ct) => Ok(await sessao.AvancarAsync(id, ct));

    /// <summary>Estado de uma apólice na demonstração: DEMO ou real em vigor.</summary>
    [HttpGet("sessao/apolices/{id:guid}")]
    public async Task<ActionResult<DemoApoliceResponse>> Apolice(Guid id, [FromServices] IDemoSessaoService sessao, CancellationToken ct) => Ok(await sessao.ObterApoliceAsync(id, ct));

    /// <summary>Proposta real já aceite pelo cliente: paga o prémio (simulado), sem vistoria, e emite a apólice. Fica na auditoria.</summary>
    [HttpPost("sessao/propostas/{id:guid}/concluir")]
    public async Task<ActionResult<DemoApoliceResponse>> ConcluirProposta(Guid id, [FromServices] IDemoSessaoService sessao, CancellationToken ct) =>
        Ok(await sessao.ConcluirPropostaAsync(id, ct));

    /// <summary>Excesso ligeiro pago a meio do período e moderado no fim: o segundo paga só a diferença.</summary>
    [HttpPost("sessao/apolices/{id:guid}/excesso-sobe")]
    public async Task<ActionResult<DemoApoliceResponse>> SubirExcesso(Guid id, [FromServices] IDemoSessaoService sessao, CancellationToken ct) => Ok(await sessao.SubirExcessoAsync(id, ct));

    /// <summary>Paga (simulado) a indemnização aprovada. Um evento em revisão espera pela decisão do Operador.</summary>
    [HttpPost("sessao/apolices/{id:guid}/pagar")]
    public async Task<ActionResult<DemoApoliceResponse>> Pagar(Guid id, [FromServices] IDemoSessaoService sessao, CancellationToken ct) => Ok(await sessao.PagarAsync(id, ct));

    /// <summary>Percorre tudo: agricultor, parcela, apólice, seca moderada, decisão, pagamento e notificação. Repetir apaga o percurso anterior.</summary>
    [HttpPost("sessao/percorrer")]
    public async Task<ActionResult<DemoPercursoResponse>> Percorrer([FromServices] IDemoSessaoService sessao, CancellationToken ct) => Ok(await sessao.PercorrerAsync(ct));

    /// <summary>Envia outra vez o mesmo evento: é rejeitado e registado como duplicado.</summary>
    [HttpPost("sessao/apolices/{id:guid}/reenviar")]
    public async Task<ActionResult<DemoApoliceResponse>> Reenviar(Guid id, [FromServices] IDemoSessaoService sessao, CancellationToken ct) => Ok(await sessao.ReenviarAsync(id, ct));

    /// <summary>Apaga 8 dias seguidos da chuva injectada e volta a avaliar: vai ao Operador.</summary>
    [HttpPost("sessao/apolices/{id:guid}/falha")]
    public async Task<ActionResult<DemoApoliceResponse>> Falhar(Guid id, [FromServices] IDemoSessaoService sessao, CancellationToken ct) => Ok(await sessao.FalharAsync(id, ct));
}
