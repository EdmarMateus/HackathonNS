using System.Security.Claims;
using System.Text.Json;
using CadeLabs.Api.Infrastructure;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Api.Controllers;

[ApiController, Authorize(Roles = "Cliente,Gestor,Operador"), Route("api/v1/sinistros")]
public sealed class SinistroController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken ct)
    {
        var q = db.Set<Sinistro>().AsNoTracking().AsQueryable();
        if (User.IsInRole("Cliente")) { var farmer = await Farmer(ct); q = q.Where(x => db.Set<Apolice>().Any(a => a.Id == x.ApoliceId && a.AgricultorId == farmer)); }
        return Ok(await q.OrderByDescending(x => x.RegistadoEm).Take(500).ToListAsync(ct));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Obter(Guid id, CancellationToken ct)
    {
        var item = await db.Set<Sinistro>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (item is null || !await CanRead(item, ct)) return NotFound(); return Ok(item);
    }

    [HttpGet("{id:guid}/evidencia")]
    public async Task<IActionResult> Evidencia(Guid id, CancellationToken ct)
    {
        var item = await db.Set<Sinistro>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (item is null || !await CanRead(item, ct)) return NotFound();
        return Ok(new { sinistroId = id, checksumSha256 = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(item.EvidenciaJson))).ToLowerInvariant(), evidencia = JsonDocument.Parse(item.EvidenciaJson).RootElement });
    }

    private async Task<bool> CanRead(Sinistro item, CancellationToken ct)
    {
        if (!User.IsInRole("Cliente")) return true;
        var farmer = await Farmer(ct);
        return farmer is not null && await db.Set<Apolice>().AnyAsync(x => x.Id == item.ApoliceId && x.AgricultorId == farmer, ct);
    }
    private async Task<Guid?> Farmer(CancellationToken ct)
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(claim, out var id) ? await db.Set<Utilizador>().Where(x => x.Id == id).Select(x => x.AgricultorId).SingleOrDefaultAsync(ct) : null;
    }
}

[ApiController, Authorize(Roles = "Operador"), Route("api/v1/analise")]
public sealed class AnaliseController(AppDbContext db) : ControllerBase
{
    [HttpGet("fila")]
    public async Task<IActionResult> Fila(CancellationToken ct) => Ok(await db.Set<Sinistro>().AsNoTracking()
        .Where(x => x.Estado == EstadoSinistroEnum.EmAnalise).OrderBy(x => x.RegistadoEm).ToListAsync(ct));

    [HttpPost("{sinistroId:guid}/decisao")]
    public async Task<IActionResult> Decidir(Guid sinistroId, DecisaoPedido pedido, CancellationToken ct)
    {
        if (pedido.Motivo.Trim().Length < 5 || !new[] { "Aprovar", "Rejeitar" }.Contains(pedido.Accao, StringComparer.OrdinalIgnoreCase)) return BadRequest();
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(claim, out var actorId)) return Unauthorized();
        var sinistro = await db.Set<Sinistro>().SingleOrDefaultAsync(x => x.Id == sinistroId, ct);
        if (sinistro is null) return NotFound();
        if (sinistro.Estado != EstadoSinistroEnum.EmAnalise) return Conflict(new { codigo = "CONFLITO", mensagem = "O sinistro já não está pendente de decisão." });
        var policy = await db.Set<Apolice>().SingleAsync(x => x.Id == sinistro.ApoliceId, ct);
        var actor = await db.Set<Utilizador>().SingleAsync(x => x.Id == actorId, ct);
        if (actor.AgricultorId == policy.AgricultorId) return Forbid();
        var approve = pedido.Accao.Equals("Aprovar", StringComparison.OrdinalIgnoreCase);
        sinistro.Decidir(approve, pedido.Motivo.Trim());
        db.Add(DecisaoOperador.Criar(Guid.NewGuid(), sinistro.Id, actorId, approve ? "Aprovar" : "Rejeitar", pedido.Motivo.Trim(), DateTimeOffset.UtcNow));
        Guid? paymentId = null;
        if (approve && sinistro.ValorIndemnizacaoAoa is > 0)
        {
            var now = DateTimeOffset.UtcNow;
            var payment = Pagamento.Criar(Guid.NewGuid(), policy.Id, sinistro.Id, TipoPagamentoEnum.Indemnizacao,
                EstadoPagamentoEnum.Pago, $"indemnizacao:{sinistro.Id:N}", sinistro.ValorIndemnizacaoAoa.Value,
                $"DEMO-{Guid.NewGuid():N}", now, now);
            paymentId = payment.Id; db.Add(payment); sinistro.MarcarPago();
            db.Add(Notificacao.Criar(Guid.NewGuid(), policy.AgricultorId, "email", "Sinistro decidido",
                $"Sinistro {sinistro.Id} aprovado; pagamento demonstrativo.", EstadoNotificacaoEnum.Pendente, now));
        }
        Auditar.Registar(db, User, HttpContext, approve ? "SinistroAprovado" : "SinistroRejeitado", "Sinistro", sinistro.Id, new { pedido.Motivo, paymentId });
        await db.SaveChangesAsync(ct);
        return Ok(new { sinistro.Id, estado = sinistro.Estado.ToString(), decisao = approve ? "Aprovado" : "Rejeitado", paymentId });
    }
}

public sealed record DecisaoPedido(string Accao, string Motivo);
