using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

[ApiController]
[Route("api/v1/parcelas")]
public class ParcelasController(IParcelaService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ParcelaResponse>>> List(Guid? fazendaId, CancellationToken ct) =>
        Ok(await service.ListAsync(fazendaId, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ParcelaResponse>> GetById(Guid id, CancellationToken ct) =>
        Ok(await service.GetByIdAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<ParcelaResponse>> Create(CreateParcelaRequest request, CancellationToken ct)
    {
        var created = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }
}
