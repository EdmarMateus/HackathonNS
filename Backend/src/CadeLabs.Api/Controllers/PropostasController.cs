using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

/// <summary>Subscrição (P4): proposta → aceitar condições → pagamento do prémio → emitir a apólice.</summary>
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

    [Authorize(Policy = Politicas.PodeVerDadosProprios)]
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PropostaResponse>>> List(CancellationToken ct) => Ok(await service.ListAsync(ct));

    [Authorize(Policy = Politicas.PodeVerDadosProprios)]
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PropostaResponse>> Get(Guid id, CancellationToken ct) => Ok(await service.GetAsync(id, ct));

    /// <summary>Aceita as condições. Não confirma cobrança.</summary>
    [Authorize(Policy = Politicas.PodeVerDadosProprios)]
    [HttpPost("{id:guid}/aceitar")]
    public async Task<ActionResult<PropostaResponse>> Aceitar(Guid id, AceitarPropostaRequest request, CancellationToken ct) =>
        Ok(await service.AceitarAsync(id, request, ct));

    /// <summary>Pede o pagamento do prémio (simulado). Repetir devolve o mesmo pagamento.</summary>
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
