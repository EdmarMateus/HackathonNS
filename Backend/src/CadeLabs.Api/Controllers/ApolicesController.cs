using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

[ApiController]
[Route("api/v1/apolices")]
public class ApolicesController(IApoliceService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ApoliceResponse>>> List(Guid? agricultorId, CancellationToken ct) =>
        Ok(await service.ListAsync(agricultorId, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApoliceResponse>> GetById(Guid id, CancellationToken ct) =>
        Ok(await service.GetByIdAsync(id, ct));

    /// <summary>Pedido de adesão. Se não for elegível, a apólice fica Recusada com o motivo.</summary>
    [HttpPost]
    public async Task<ActionResult<ApoliceResponse>> Create(CreateApoliceRequest request, CancellationToken ct)
    {
        var created = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Fases, chuva por dia, cálculo passo a passo e indemnização: explica a decisão.</summary>
    [HttpGet("{id:guid}/acompanhamento")]
    public async Task<ActionResult<AcompanhamentoResponse>> Acompanhamento(
        Guid id, [FromServices] IAcompanhamentoService acompanhamento, CancellationToken ct) =>
        Ok(await acompanhamento.GetAsync(id, ct));

    [HttpPost("{id:guid}/pagamento-simulado")]
    public async Task<ActionResult<ApoliceResponse>> PagarSimulado(Guid id, CancellationToken ct) =>
        Ok(await service.PagarSimuladoAsync(id, ct));
}
