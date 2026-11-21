using System.Security.Claims;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Infrastructure.Data;
using CadeLabs.Api.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Api.Controllers;

[ApiController, Authorize, Route("api/v1/parcelas")]
public sealed class ParcelaController(AppDbContext db) : ControllerBase
{
    [HttpPost, Authorize(Roles = "Cliente,Gestor")]
    public async Task<IActionResult> Criar(ParcelaPedido p, CancellationToken ct)
    {
        var agricultorId = User.IsInRole(nameof(PerfilUtilizadorEnum.Gestor)) ? p.AgricultorId : await AgricultorDoUtilizador(ct);
        if (agricultorId is null) return Forbid();
        if (!await db.Set<Agricultor>().AnyAsync(x => x.Id == agricultorId, ct)) return NotFound(new { codigo = "AGRICULTOR_INEXISTENTE" });
        if (p.AreaHectares <= 0 || p.Latitude is < -90 or > 90 || p.Longitude is < -180 or >= 180)
            return BadRequest(new { codigo = "VALIDACAO", mensagem = "Área deve ser positiva; coordenadas devem estar em graus decimais válidos." });
        var item = Parcela.Criar(Guid.NewGuid(), agricultorId.Value, p.Nome.Trim(), p.AreaHectares, p.Latitude, p.Longitude, DateTimeOffset.UtcNow);
        db.Add(item); Auditar.Registar(db, User, HttpContext, "ParcelaCriada", "Parcela", item.Id);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Obter), new { id = item.Id }, item);
    }

    [HttpGet, Authorize(Roles = "Cliente,Gestor")]
    public async Task<IActionResult> Listar(CancellationToken ct)
    {
        var id = await AgricultorDoUtilizador(ct);
        var query = db.Set<Parcela>().AsNoTracking();
        if (!User.IsInRole(nameof(PerfilUtilizadorEnum.Gestor)))
        {
            if (id is null) return Forbid();
            query = query.Where(x => x.AgricultorId == id);
        }
        return Ok(await query.OrderBy(x => x.Nome).ToListAsync(ct));
    }

    [HttpGet("{id:guid}"), Authorize(Roles = "Cliente,Gestor")]
    public async Task<IActionResult> Obter(Guid id, CancellationToken ct)
    {
        var item = await db.Set<Parcela>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        return item is null || !await PodeAceder(item.AgricultorId, ct) ? NotFound() : Ok(item);
    }

    [HttpPut("{id:guid}"), Authorize(Roles = "Cliente,Gestor")]
    public async Task<IActionResult> Actualizar(Guid id, ParcelaPedido p, CancellationToken ct)
    {
        var item = await db.Set<Parcela>().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (item is null || !await PodeAceder(item.AgricultorId, ct)) return NotFound();
        if (p.AreaHectares <= 0 || p.Latitude is < -90 or > 90 || p.Longitude is < -180 or >= 180) return BadRequest();
        item.Actualizar(p.Nome.Trim(), p.AreaHectares, p.Latitude, p.Longitude);
        Auditar.Registar(db, User, HttpContext, "ParcelaActualizada", "Parcela", item.Id);
        await db.SaveChangesAsync(ct); return Ok(item);
    }

    [HttpDelete("{id:guid}"), Authorize(Roles = "Cliente,Gestor")]
    public async Task<IActionResult> Excluir(Guid id, CancellationToken ct)
    {
        var item = await db.Set<Parcela>().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (item is null || !await PodeAceder(item.AgricultorId, ct)) return NotFound();
        if (await db.Set<Campanha>().AnyAsync(x => x.ParcelaId == id, ct)) return Conflict(new { codigo = "CONFLITO", mensagem = "A parcela tem campanhas associadas." });
        Auditar.Registar(db, User, HttpContext, "ParcelaEliminada", "Parcela", item.Id);
        db.Remove(item); await db.SaveChangesAsync(ct); return NoContent();
    }

    private async Task<Guid?> AgricultorDoUtilizador(CancellationToken ct)
    {
        var uid = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(uid, out var id)) return null;
        return await db.Set<Utilizador>().Where(x => x.Id == id && x.Activo).Select(x => x.AgricultorId).SingleOrDefaultAsync(ct);
    }
    private async Task<bool> PodeAceder(Guid owner, CancellationToken ct) =>
        User.IsInRole(nameof(PerfilUtilizadorEnum.Gestor)) || await AgricultorDoUtilizador(ct) == owner;
}

public sealed record ParcelaPedido(string Nome, decimal AreaHectares, decimal Latitude, decimal Longitude, Guid? AgricultorId = null);
