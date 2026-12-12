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

    /// <summary>Prémio (passos), fases (janela, acumulado, gatilho, saída, severidade, valor), decisão, fontes e linha do tempo.</summary>
    [HttpGet("{id:guid}/explicacao")]
    public async Task<ActionResult<ExplicacaoResponse>> Explicacao(
        Guid id, [FromServices] IExplicacaoService explicacao, CancellationToken ct) =>
        Ok(await explicacao.GetAsync(id, ct));

    /// <summary>Simula o pagamento ao agricultor da indemnização calculada.</summary>
    [HttpPost("{id:guid}/indemnizacao/pagamento-simulado")]
    public async Task<ActionResult<IndemnizacaoResponse>> PagarIndemnizacao(Guid id, CancellationToken ct) =>
        Ok(await service.PagarIndemnizacaoSimuladaAsync(id, ct));

    [HttpPost("{id:guid}/pagamento-simulado")]
    public async Task<ActionResult<ApoliceResponse>> PagarSimulado(Guid id, CancellationToken ct) =>
        Ok(await service.PagarSimuladoAsync(id, ct));
}
