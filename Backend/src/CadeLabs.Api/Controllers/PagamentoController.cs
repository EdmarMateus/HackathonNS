using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Security.Claims;
using CadeLabs.Api.Infrastructure;
using CadeLabs.Domain.Enums;
using CadeLabs.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Api.Controllers;

[ApiController, Route("api/v1/pagamentos")]
public sealed class PagamentoController(AppDbContext db, IConfiguration config) : ControllerBase
{
    [Authorize(Roles = "Cliente,Gestor"), HttpGet]
    public async Task<IActionResult> Listar(CancellationToken ct)
    {
        var q = db.Set<CadeLabs.Domain.Entities.Pagamento>().AsNoTracking().AsQueryable();
        if (User.IsInRole("Cliente"))
        {
            var farmer = await AgricultorActual(ct);
            if (farmer is null) return Ok(Array.Empty<object>());
            q = q.Where(x => db.Set<CadeLabs.Domain.Entities.Apolice>().Any(p => p.Id == x.ApoliceId && p.AgricultorId == farmer));
        }
        return Ok(await q.OrderByDescending(x => x.CriadoEm).Take(500).ToListAsync(ct));
    }

    [AllowAnonymous, HttpPost("webhook")]
    public async Task<IActionResult> Webhook(CancellationToken ct)
    {
        var secret = config["Payments:WebhookSecret"];
        if (string.IsNullOrWhiteSpace(secret)) return StatusCode(503, new { codigo = "WEBHOOK_NAO_CONFIGURADO" });
        using var reader = new StreamReader(Request.Body);
        var body = await reader.ReadToEndAsync(ct);
        var signature = Request.Headers["X-Webhook-Signature"].ToString();
        var expected = Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(body))).ToLowerInvariant();
        var provided = signature.StartsWith("sha256=", StringComparison.OrdinalIgnoreCase) ? signature[7..].ToLowerInvariant() : signature.ToLowerInvariant();
        if (!FixedEquals(expected, provided)) return Unauthorized(new { codigo = "ASSINATURA_INVALIDA" });
        using var json = JsonDocument.Parse(body);
        var root = json.RootElement;
        var key = root.TryGetProperty("idempotencyKey", out var k) ? k.GetString() : null;
        var reference = root.TryGetProperty("referencia", out var r) ? r.GetString() : null;
        var state = root.TryGetProperty("estado", out var s) ? s.GetString() : null;
        if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(reference) || !string.Equals(state, "Pago", StringComparison.OrdinalIgnoreCase)) return BadRequest();
        var payment = await db.Set<CadeLabs.Domain.Entities.Pagamento>().SingleOrDefaultAsync(x => x.ChaveIdempotencia == key, ct);
        if (payment is null) return NotFound();
        if (payment.Estado == EstadoPagamentoEnum.Pago) return Ok(new { payment.Id, duplicado = true });
        payment.ConfirmarPagamento(reference, DateTimeOffset.UtcNow);
        Auditar.Registar(db, User, HttpContext, "WebhookPagamentoConfirmado", "Pagamento", payment.Id, new { reference });
        await db.SaveChangesAsync(ct);
        return Ok(new { payment.Id, estado = payment.Estado.ToString() });
    }

    private static bool FixedEquals(string expected, string provided)
    {
        try { return CryptographicOperations.FixedTimeEquals(Convert.FromHexString(expected), Convert.FromHexString(provided)); }
        catch (FormatException) { return false; }
    }
    private async Task<Guid?> AgricultorActual(CancellationToken ct)
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(claim, out var id) ? await db.Set<CadeLabs.Domain.Entities.Utilizador>().Where(x => x.Id == id).Select(x => x.AgricultorId).SingleOrDefaultAsync(ct) : null;
    }
}
