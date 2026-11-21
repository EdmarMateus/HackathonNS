using System.Security.Claims;
using CadeLabs.Api.Infrastructure;
using CadeLabs.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Api.Controllers;

[ApiController, Authorize(Roles = "Cliente"), Route("api/v1/notificacoes")]
public sealed class NotificacaoController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken ct)
    {
        var farmer = await AgricultorActual(ct);
        if (farmer is null) return Ok(Array.Empty<object>());
        return Ok(await db.Set<CadeLabs.Domain.Entities.Notificacao>().AsNoTracking().Where(x => x.AgricultorId == farmer).OrderByDescending(x => x.CriadaEm).Take(200).ToListAsync(ct));
    }

    [HttpPost("{id:guid}/lida")]
    public async Task<IActionResult> MarcarLida(Guid id, CancellationToken ct)
    {
        var farmer = await AgricultorActual(ct);
        var item = await db.Set<CadeLabs.Domain.Entities.Notificacao>().SingleOrDefaultAsync(x => x.Id == id && x.AgricultorId == farmer, ct);
        if (item is null) return NotFound();
        if (item.LidaEm is null)
        {
            item.MarcarLida(DateTimeOffset.UtcNow);
            Auditar.Registar(db, User, HttpContext, "NotificacaoLida", "Notificacao", item.Id);
            await db.SaveChangesAsync(ct);
        }
        return Ok(new { item.Id, item.LidaEm });
    }

    private async Task<Guid?> AgricultorActual(CancellationToken ct)
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(claim, out var id) ? await db.Set<CadeLabs.Domain.Entities.Utilizador>().Where(x => x.Id == id).Select(x => x.AgricultorId).SingleOrDefaultAsync(ct) : null;
    }
}
