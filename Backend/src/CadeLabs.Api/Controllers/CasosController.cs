using Microsoft.AspNetCore.Authorization;
using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

/// <summary>Processos (casos) PR-0001…: abertos pelo motor, pelo agricultor ou pelo funcionário; decididos pelo funcionário.</summary>
[ApiController]
[Route("api/v1/casos")]
public class CasosController(ICasoService service) : ControllerBase
{
    [Authorize(Policy = Politicas.PodeVerDadosProprios)]
    [HttpPost]
    public async Task<ActionResult<CasoDetalheResponse>> Criar(CreateCasoRequest request, CancellationToken ct)
    {
        var caso = await service.CriarAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = caso.Id }, caso);
    }

    [Authorize(Policy = Politicas.PodeVerDadosProprios)]
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CasoResumoResponse>>> List(
        [FromQuery] EstadoCaso? estado, [FromQuery] TipoCaso? tipo, [FromQuery] PrioridadeCaso? prioridade,
        [FromQuery] Guid? agricultorId, CancellationToken ct) =>
        Ok(await service.ListAsync(estado, tipo, prioridade, agricultorId, ct));

    /// <summary>Detalhe com contexto (apólice, avaliações, indemnização, eventos), linha do tempo e decisões possíveis.
    /// Com X-Demo-Perfil: Agricultor só vê as entradas visíveis ao agricultor e nenhuma decisão.</summary>
    [Authorize(Policy = Politicas.PodeVerDadosProprios)]
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CasoDetalheResponse>> Get(Guid id, CancellationToken ct) =>
        Ok(await service.GetAsync(id, ct));

    [Authorize(Policy = Politicas.PodeVerDadosProprios)]
    [HttpPost("{id:guid}/mensagens")]
    public async Task<ActionResult<CasoDetalheResponse>> Mensagem(Guid id, MensagemCasoRequest request, CancellationToken ct) =>
        Ok(await service.AdicionarMensagemAsync(id, request, ct));

    /// <summary>tipo ∈ AutorizarPagamento | SuspenderPagamento | RetomarPagamento | ReprocessarAvaliacao | PedirInformacao | Encerrar.</summary>
    [Authorize(Policy = Politicas.PodeDecidir)]
    [HttpPost("{id:guid}/decisao")]
    public async Task<ActionResult<CasoDetalheResponse>> Decisao(Guid id, DecisaoCasoRequest request, CancellationToken ct) =>
        Ok(await service.DecidirAsync(id, request, ct));
}
