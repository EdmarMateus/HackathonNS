using Microsoft.AspNetCore.Authorization;
using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

/// <summary>O Cliente só chega às suas (404 nas alheias); Gestor e Operador a toda a carteira.</summary>
[Authorize(Policy = Politicas.PodeGerirPropriaCarteira)]
[ApiController]
[Route("api/v1/fazendas")]
public class FazendasController(IFazendaService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<FazendaResponse>>> List(Guid? agricultorId, CancellationToken ct) =>
        Ok(await service.ListAsync(agricultorId, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<FazendaResponse>> GetById(Guid id, CancellationToken ct) =>
        Ok(await service.GetByIdAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<FazendaResponse>> Create(CreateFazendaRequest request, CancellationToken ct)
    {
        var created = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Alterar nome, área e/ou localização ({ "area": { "valor": 2.5, "unidade": "km2" } }).</summary>
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<FazendaResponse>> Update(Guid id, UpdateFazendaRequest request, CancellationToken ct) =>
        Ok(await service.UpdateAsync(id, request, ct));
}
