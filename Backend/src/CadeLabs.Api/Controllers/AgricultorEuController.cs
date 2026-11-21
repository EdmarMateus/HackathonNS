using System.Security.Claims;
using CadeLabs.Application.Dtos.Requests;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Entities;
using CadeLabs.Infrastructure.Data;
using CadeLabs.Api.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Api.Controllers;

[ApiController, Authorize(Roles = "Cliente"), Route("api/v1/agricultores/eu")]
public sealed class AgricultorEuController(AppDbContext db, IAgricultorService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Obter(CancellationToken ct)
    {
        var id = await AgricultorId(ct);
        if (id is null) return NotFound();
        var agricultor = await service.ObterAsync(id.Value, ct);
        return agricultor is null ? NotFound() : Ok(agricultor);
    }

    [HttpPut]
    public async Task<IActionResult> Actualizar(ActualizarAgricultorPedido pedido, CancellationToken ct)
    {
        var id = await AgricultorId(ct);
        if (id is null) return NotFound();
        var agricultor = await service.ActualizarAsync(id.Value, pedido, ct);
        if (agricultor is not null)
        {
            Auditar.Registar(db, User, HttpContext, "AgricultorProprioActualizado", "Agricultor", id.Value);
            await db.SaveChangesAsync(ct);
        }
        return agricultor is null ? NotFound() : Ok(agricultor);
    }

    private async Task<Guid?> AgricultorId(CancellationToken ct)
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(claim, out var uid)
            ? await db.Set<Utilizador>().Where(x => x.Id == uid && x.Activo).Select(x => x.AgricultorId).SingleOrDefaultAsync(ct)
            : null;
    }
}
