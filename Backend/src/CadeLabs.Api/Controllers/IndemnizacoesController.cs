using Microsoft.AspNetCore.Authorization;
using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

/// <summary>Indemnizações: o valor vem do índice e nunca se edita; só se autoriza, suspende ou paga (simulação).</summary>
[ApiController]
[Route("api/v1/indemnizacoes")]
public class IndemnizacoesController(IIndemnizacaoService service) : ControllerBase
{
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<IndemnizacaoListaResponse>>> List(
        [FromQuery] EstadoIndemnizacao? estado, [FromQuery] Guid? apoliceId, [FromQuery] Guid? agricultorId, CancellationToken ct) =>
        Ok(await service.ListAsync(estado, apoliceId, agricultorId, ct));

    /// <summary>Só de AguardaAutorizacao (ou Calculada, legado).</summary>
    [Authorize(Policy = Politicas.PodeDecidir)]
    [HttpPost("{id:guid}/autorizar")]
    public async Task<ActionResult<IndemnizacaoListaResponse>> Autorizar(Guid id, CancellationToken ct) =>
        Ok(await service.AutorizarAsync(id, ct));

    /// <summary>Só de Autorizada → PagaSimulada. Repetir não faz nada.</summary>
    [Authorize(Policy = Politicas.PodeDecidir)]
    [HttpPost("{id:guid}/confirmar-pagamento-simulado")]
    public async Task<ActionResult<IndemnizacaoListaResponse>> ConfirmarPagamento(Guid id, CancellationToken ct) =>
        Ok(await service.ConfirmarPagamentoSimuladoAsync(id, ct));

    /// <summary>Autorizada ou a aguardar autorização → Suspensa. Exige o motivo (o que falta), que é enviado ao agricultor.</summary>
    [Authorize(Policy = Politicas.PodeDecidir)]
    [HttpPost("{id:guid}/suspender")]
    public async Task<ActionResult<IndemnizacaoListaResponse>> Suspender(Guid id, [FromBody] SuspenderIndemnizacaoRequest request, CancellationToken ct) =>
        Ok(await service.SuspenderEGravarAsync(id, request.Motivo, ct));

    /// <summary>Suspensa → Autorizada (se já tinha sido autorizada) ou AguardaAutorizacao.</summary>
    [Authorize(Policy = Politicas.PodeDecidir)]
    [HttpPost("{id:guid}/retomar")]
    public async Task<ActionResult<IndemnizacaoListaResponse>> Retomar(Guid id, CancellationToken ct) =>
        Ok(await service.RetomarEGravarAsync(id, ct));
}

public record SuspenderIndemnizacaoRequest(string? Motivo);
