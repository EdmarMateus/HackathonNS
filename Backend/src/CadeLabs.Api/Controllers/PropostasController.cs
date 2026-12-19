using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using CadeLabs.Application.Services;
using CadeLabs.Domain.Enums;
using CadeLabs.Api.Infra;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

/// <summary>Subscrição (P4): proposta → aceitar condições → vistoria presencial → pagamento do prémio → emitir a apólice.</summary>
[ApiController]
[Route("api/v1/propostas")]
public class PropostasController(IPropostaService service) : ControllerBase
{
    /// <summary>Cota e fixa a proposta até expirar (COTACAO_VALIDADE_DIAS).</summary>
    [Authorize(Policy = Politicas.PodeVerDadosProprios)]
    [HttpPost]
    public async Task<ActionResult<PropostaResponse>> Create(CreatePropostaRequest request, CancellationToken ct)
    {
        var criada = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = criada.Id }, criada);
    }

    /// <summary>Sem parâmetros: a lista antiga (array). Com estado, produtoId, provincia, q, pagina ou tamanho (A5): página com agricultor,
    /// fazenda, parcela, produto e versão, capital, prémio, vigência, estado e etapas. O Cliente só vê as suas.</summary>
    [Authorize(Policy = Politicas.PodeVerDadosProprios)]
    [HttpGet]
    [ProducesResponseType(typeof(PaginaNumeradaResponse<PropostaListaItemResponse>), 200)]
    public async Task<IActionResult> List([FromServices] ICarteiraService carteira, [FromQuery] EstadoProposta? estado,
        [FromQuery] Guid? produtoId, [FromQuery] Provincia? provincia, [FromQuery] string? q, [FromQuery] int? pagina, [FromQuery] int? tamanho,
        CancellationToken ct) =>
        estado is null && produtoId is null && provincia is null && q is null && pagina is null && tamanho is null
            ? Ok(await service.ListAsync(ct))
            : Ok(await carteira.PropostasAsync(estado, produtoId, provincia, q, pagina, tamanho, ct));

    /// <summary>A6: cobrança do prémio desta proposta (valor, referência de 9 dígitos, métodos e estado). O Cliente só nas suas (404).</summary>
    [Authorize(Policy = Politicas.PodeVerDadosProprios)]
    [HttpGet("{id:guid}/pagamento")]
    public async Task<ActionResult<PagamentoPropostaResponse>> VerPagamento(Guid id, [FromServices] ICarteiraService carteira, CancellationToken ct) =>
        Ok(await carteira.PagamentoPropostaAsync(id, ct));

    /// <summary>
    /// A6: paga o prémio (simulação) com o método escolhido. Aceita Idempotency-Key: repetir devolve o mesmo resultado e nunca cobra duas
    /// vezes. Só em Development, Staging e Testing (noutros 404).
    /// </summary>
    [Authorize(Policy = Politicas.PodeVerDadosProprios)]
    [HttpPost("{id:guid}/pagamento/simular")]
    [Idempotente]
    public async Task<ActionResult<PagamentoPropostaResponse>> SimularPagamento(Guid id, SimularPagamentoRequest request,
        [FromServices] ICarteiraService carteira, [FromServices] IWebHostEnvironment ambiente, CancellationToken ct)
    {
        if (!(ambiente.IsDevelopment() || ambiente.IsStaging() || ambiente.IsEnvironment("Testing")))
            return NotFound();
        return Ok(await carteira.SimularPagamentoAsync(id, request, ct));
    }

    [Authorize(Policy = Politicas.PodeVerDadosProprios)]
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PropostaResponse>> Get(Guid id, CancellationToken ct) => Ok(await service.GetAsync(id, ct));

    /// <summary>Aceita as condições e avisa a equipa da NOSSA para enviar um inspector. Não confirma cobrança.</summary>
    [Authorize(Policy = Politicas.PodeVerDadosProprios)]
    [HttpPost("{id:guid}/aceitar")]
    public async Task<ActionResult<PropostaResponse>> Aceitar(Guid id, AceitarPropostaRequest request, CancellationToken ct) =>
        Ok(await service.AceitarAsync(id, request, ct));

    /// <summary>Envia um Inspector à fazenda para validar a proposta aceite (cria a missão; o Inspector marca a visita). Uma de cada vez:
    /// 409 VISTORIA_JA_ATRIBUIDA.</summary>
    [Authorize(Policy = Politicas.PodeGerirMissoes)]
    [HttpPost("{id:guid}/vistoria")]
    public async Task<ActionResult<PropostaResponse>> AtribuirVistoria(Guid id, AtribuirVistoriaRequest request,
        [FromServices] IVistoriaPropostaService vistorias, CancellationToken ct)
    {
        await vistorias.AtribuirAsync(id, request, ct);
        return Ok(await service.GetAsync(id, ct));
    }

    /// <summary>Recusa uma proposta aceite e ainda por pagar, com motivo (visível ao agricultor); cancela a vistoria em curso.</summary>
    [Authorize(Policy = Politicas.PodeGerirMissoes)]
    [HttpPost("{id:guid}/recusar")]
    public async Task<ActionResult<PropostaResponse>> Recusar(Guid id, RecusarPropostaRequest request,
        [FromServices] IVistoriaPropostaService vistorias, CancellationToken ct)
    {
        await vistorias.RecusarAsync(id, request, ct);
        return Ok(await service.GetAsync(id, ct));
    }

    /// <summary>Pede o pagamento do prémio (simulado). Só com os dados validados pelo Inspector (409 VISTORIA_POR_APROVAR). Repetir devolve o mesmo pagamento.</summary>
    [Authorize(Policy = Politicas.PodeVerDadosProprios)]
    [HttpPost("{id:guid}/pagamento")]
    public async Task<ActionResult<PagamentoPremioResponse>> Pagamento(Guid id, CancellationToken ct) =>
        Ok(await service.PedirPagamentoAsync(id, ct));

    /// <summary>Emite a apólice (NS-AAAA-NNNNNN). Só com o prémio confirmado; uma segunda vez dá 409 PROPOSTA_JA_EMITIDA. O Cliente só nas suas (D3).</summary>
    [Authorize(Policy = Politicas.PodeEmitirApolice)]
    [HttpPost("{id:guid}/emitir")]
    public async Task<ActionResult<ApoliceResponse>> Emitir(Guid id, CancellationToken ct) => Ok(await service.EmitirAsync(id, ct));
}

[ApiController]
[Route("api/v1/pagamentos-premio")]
public class PagamentosPremioController(IPropostaService service, IWebHostEnvironment ambiente) : ControllerBase
{
    /// <summary>Confirma um pagamento do prémio (simulação). Só em Development e Staging (e Testing, para os testes); noutros 404.</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpPost("{id:guid}/simular-confirmacao")]
    public async Task<ActionResult<PagamentoPremioResponse>> SimularConfirmacao(Guid id, CancellationToken ct)
    {
        if (!(ambiente.IsDevelopment() || ambiente.IsStaging() || ambiente.IsEnvironment("Testing")))
            return NotFound();
        return Ok(await service.SimularConfirmacaoAsync(id, ct));
    }
}
