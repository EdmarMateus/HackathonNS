using System.Security.Claims;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Infrastructure.Data;
using CadeLabs.Api.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Api.Controllers;

[ApiController, Authorize, Route("api/v1/campanhas")]
public sealed class CampanhaController(AppDbContext db) : ControllerBase
{
    [HttpPost, Authorize(Roles = "Cliente")]
    public async Task<IActionResult> Criar(CampanhaPedido p, CancellationToken ct)
    {
        if (p.DataPlantio > p.DataInicio || p.DataInicio > p.DataFim) return BadRequest(new { codigo = "VALIDACAO", mensagem = "As datas devem respeitar plantio ≤ início ≤ fim." });
        var agricultor = await AgricultorActual(ct);
        var parcela = await db.Set<Parcela>().SingleOrDefaultAsync(x => x.Id == p.ParcelaId, ct);
        if (parcela is null || parcela.AgricultorId != agricultor) return NotFound();
        var produto = await db.Set<Produto>().SingleOrDefaultAsync(x => x.Id == p.ProdutoId && x.Estado == EstadoProdutoEnum.Aprovado, ct);
        if (produto is null) return NotFound(new { codigo = "PRODUTO_INDISPONIVEL" });
        if (!RegiaoProduto.TryBounds(produto.RegiaoJson, out var latMin, out var latMax, out var lonMin, out var lonMax) ||
            parcela.Latitude < latMin || parcela.Latitude > latMax || parcela.Longitude < lonMin || parcela.Longitude > lonMax)
            return UnprocessableEntity(new { codigo = "FORA_DA_REGIAO", mensagem = "As coordenadas da parcela estão fora da região aprovada pelo produto." });
        var item = Campanha.Criar(Guid.NewGuid(), p.ParcelaId, p.ProdutoId, p.Nome.Trim(), p.Cultura.Trim(), p.SistemaProducao.Trim(),
            p.DataPlantio, p.DataInicio, p.DataFim, EstadoCampanhaEnum.Planeada, DateTimeOffset.UtcNow);
        db.Add(item); Auditar.Registar(db, User, HttpContext, "CampanhaCriada", "Campanha", item.Id);
        await db.SaveChangesAsync(ct); return CreatedAtAction(nameof(Obter), new { id = item.Id }, item);
    }

    [HttpGet, Authorize(Roles = "Cliente,Gestor")]
    public async Task<IActionResult> Listar([FromQuery] Guid? parcelaId, CancellationToken ct)
    {
        var q = db.Set<Campanha>().AsNoTracking().AsQueryable();
        if (parcelaId.HasValue) q = q.Where(x => x.ParcelaId == parcelaId.Value);
        if (User.IsInRole("Cliente"))
        {
            var agricultor = await AgricultorActual(ct);
            q = q.Where(x => db.Set<Parcela>().Any(p => p.Id == x.ParcelaId && p.AgricultorId == agricultor));
        }
        return Ok(await q.OrderByDescending(x => x.CriadaEm).ToListAsync(ct));
    }

    [HttpGet("{id:guid}"), Authorize(Roles = "Cliente,Gestor")]
    public async Task<IActionResult> Obter(Guid id, CancellationToken ct)
    {
        var item = await db.Set<Campanha>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (item is null || !await PodeAceder(item.ParcelaId, ct)) return NotFound(); return Ok(item);
    }

    [HttpPut("{id:guid}"), Authorize(Roles = "Cliente,Gestor")]
    public async Task<IActionResult> Actualizar(Guid id, CampanhaPedido p, CancellationToken ct)
    {
        var item = await db.Set<Campanha>().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (item is null || !await PodeAceder(item.ParcelaId, ct)) return NotFound();
        if (await db.Set<Apolice>().AnyAsync(x => x.CampanhaId == id, ct)) return Conflict(new { codigo = "CONFLITO", mensagem = "A campanha já tem apólice e não pode ser alterada." });
        if (p.DataPlantio > p.DataInicio || p.DataInicio > p.DataFim) return BadRequest();
        item.Actualizar(p.Nome.Trim(), p.Cultura.Trim(), p.SistemaProducao.Trim(), p.DataPlantio, p.DataInicio, p.DataFim);
        Auditar.Registar(db, User, HttpContext, "CampanhaActualizada", "Campanha", item.Id);
        await db.SaveChangesAsync(ct); return Ok(item);
    }

    private async Task<Guid?> AgricultorActual(CancellationToken ct)
    {
        var uid = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(uid, out var id) ? await db.Set<Utilizador>().Where(x => x.Id == id).Select(x => x.AgricultorId).SingleOrDefaultAsync(ct) : null;
    }
    private async Task<bool> PodeAceder(Guid parcelaId, CancellationToken ct)
    {
        if (User.IsInRole("Gestor")) return true;
        var agricultorId = await AgricultorActual(ct);
        return agricultorId is not null && await db.Set<Parcela>().AnyAsync(x => x.Id == parcelaId && x.AgricultorId == agricultorId, ct);
    }
}

public sealed record CampanhaPedido(Guid ParcelaId, Guid ProdutoId, string Nome, string Cultura, string SistemaProducao,
    DateOnly DataPlantio, DateOnly DataInicio, DateOnly DataFim);
