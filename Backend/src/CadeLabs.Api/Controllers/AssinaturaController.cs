using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using CadeLabs.Api.Infrastructure;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Rules;
using CadeLabs.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Api.Controllers;

[ApiController, Authorize(Roles = "Cliente"), Route("api/v1/simulacoes/{id:guid}")]
public sealed class AssinaturaController(AppDbContext db) : ControllerBase
{
    [HttpPost("aceitar")]
    public async Task<IActionResult> Aceitar(Guid id, AceitarPedido pedido, CancellationToken ct)
    {
        if (!pedido.Aceita) return BadRequest(new { codigo = "VALIDACAO", mensagem = "A aceitação deve ser explícita." });
        var owner = await AgricultorActual(ct);
        var sim = await db.Set<Simulacao>().SingleOrDefaultAsync(x => x.Id == id && x.AgricultorId == owner, ct);
        if (sim is null) return NotFound();
        if (sim.ExpiraEm <= DateTimeOffset.UtcNow || sim.PremioPagoEm is not null) return Conflict(new { codigo = "CONFLITO", mensagem = "A simulação expirou ou já foi liquidada." });
        var product = await db.Set<Produto>().AsNoTracking().SingleAsync(x => x.Id == sim.ProdutoId, ct);
        var version = $"v{sim.VersaoRegras}";
        if (!string.Equals(pedido.VersaoCondicoes, version, StringComparison.Ordinal)) return Conflict(new { codigo = "VERSAO_CONDICOES_DESACTUALIZADA", versaoEsperada = version });
        sim.Aceitar(version, DateTimeOffset.UtcNow);
        Auditar.Registar(db, User, HttpContext, "SimulacaoAceite", "Simulacao", sim.Id, new { versao = version, produtoId = product.Id });
        await db.SaveChangesAsync(ct); return Ok(new { sim.Id, aceita = true, versaoCondicoes = version, sim.AceiteEm });
    }

    [HttpPost("pagar-premio")]
    public async Task<IActionResult> Pagar(Guid id, CancellationToken ct)
    {
        var idem = Request.Headers["Idempotency-Key"].ToString().Trim();
        if (idem.Length is < 8 or > 160) return BadRequest(new { codigo = "VALIDACAO", mensagem = "Envia Idempotency-Key com 8 a 160 caracteres." });
        var owner = await AgricultorActual(ct);
        var sim = await db.Set<Simulacao>().SingleOrDefaultAsync(x => x.Id == id && x.AgricultorId == owner, ct);
        if (sim is null) return NotFound();
        var previous = await db.Set<Pagamento>().AsNoTracking().SingleOrDefaultAsync(x => x.ChaveIdempotencia == idem, ct);
        if (previous is not null)
        {
            var existingPolicy = await db.Set<Apolice>().AsNoTracking().SingleOrDefaultAsync(x => x.SimulacaoId == sim.Id && x.Id == previous.ApoliceId, ct);
            return existingPolicy is null ? Conflict(new { codigo = "CONFLITO", mensagem = "A chave de idempotência já foi usada." }) : Ok(new { apoliceId = existingPolicy.Id, existingPolicy.Numero, pagamentoId = previous.Id, duplicado = true });
        }
        if (sim.ExpiraEm <= DateTimeOffset.UtcNow || sim.AceiteEm is null || sim.PremioPagoEm is not null)
            return Conflict(new { codigo = "CONFLITO", mensagem = "A simulação precisa de estar válida e aceite antes do pagamento." });
        var product = await db.Set<Produto>().AsNoTracking().SingleAsync(x => x.Id == sim.ProdutoId, ct);
        var campaign = await db.Set<Campanha>().AsNoTracking().SingleAsync(x => x.Id == sim.CampanhaId, ct);
        var snapshot = JsonSerializer.Serialize(new { produto = product, regras = product.RegrasJson, versao = sim.VersaoRegras, campanha = campaign });
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(snapshot))).ToLowerInvariant();
        var now = DateTimeOffset.UtcNow;
        var apoliceId = Guid.NewGuid();
        var policy = Apolice.Criar(apoliceId, sim.Id, sim.AgricultorId, sim.ParcelaId, sim.CampanhaId, sim.ProdutoId,
            $"CL-{now:yyyyMMdd}-{Guid.NewGuid():N}"[..20], EstadoApoliceEnum.Activa, campaign.DataInicio, campaign.DataFim,
            campaign.DataInicio, campaign.DataFim, sim.CapitalAoa, sim.PremioAoa, snapshot, hash, now);
        var payment = Pagamento.Criar(Guid.NewGuid(), policy.Id, null, TipoPagamentoEnum.Premio,
            EstadoPagamentoEnum.Pago, idem, sim.PremioAoa, $"DEMO-{Guid.NewGuid():N}", now, now);
        sim.LiquidarPremio(payment.ReferenciaFornecedor!, now);
        db.Add(policy); db.Add(payment);
        db.Add(Notificacao.Criar(Guid.NewGuid(), sim.AgricultorId, "email", "Apólice emitida", $"A apólice {policy.Numero} foi emitida. Pagamento simulado.", EstadoNotificacaoEnum.Pendente, now));
        Auditar.Registar(db, User, HttpContext, "PremioPagoApoliceEmitida", "Apolice", policy.Id, new { simulacaoId = sim.Id, payment.Id, hash });
        await db.SaveChangesAsync(ct);
        return Created($"/api/v1/apolices/{policy.Id}", new { apoliceId = policy.Id, policy.Numero, pagamentoId = payment.Id, estado = policy.Estado.ToString(), pagamento = "simulado" });
    }

    private async Task<Guid?> AgricultorActual(CancellationToken ct)
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(claim, out var id) ? await db.Set<Utilizador>().Where(x => x.Id == id).Select(x => x.AgricultorId).SingleOrDefaultAsync(ct) : null;
    }
}

[ApiController, Authorize(Roles = "Cliente,Gestor"), Route("api/v1/apolices")]
public sealed class ApoliceController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken ct)
    {
        var q = db.Set<Apolice>().AsNoTracking().AsQueryable();
        if (User.IsInRole("Cliente"))
        {
            var farmer = await AgricultorActual(ct);
            if (farmer is null) return Ok(Array.Empty<object>());
            q = q.Where(x => x.AgricultorId == farmer);
        }
        return Ok(await q.OrderByDescending(x => x.EmitidaEm).ToListAsync(ct));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Obter(Guid id, CancellationToken ct)
    {
        var q = db.Set<Apolice>().AsNoTracking().Where(x => x.Id == id);
        if (User.IsInRole("Cliente")) { var farmer = await AgricultorActual(ct); q = q.Where(x => x.AgricultorId == farmer); }
        var item = await q.SingleOrDefaultAsync(ct); return item is null ? NotFound() : Ok(item);
    }

    [HttpGet("{id:guid}/documento")]
    public async Task<IActionResult> Documento(Guid id, CancellationToken ct)
    {
        var q = db.Set<Apolice>().AsNoTracking().Where(x => x.Id == id);
        if (User.IsInRole("Cliente")) { var farmer = await AgricultorActual(ct); q = q.Where(x => x.AgricultorId == farmer); }
        var item = await q.SingleOrDefaultAsync(ct); if (item is null) return NotFound();
        var html = $"<!doctype html><html lang=\"pt\"><meta charset=\"utf-8\"><title>Apólice {HtmlEncoder.Default.Encode(item.Numero)}</title><body><h1>Apólice {HtmlEncoder.Default.Encode(item.Numero)}</h1><p>Estado: {item.Estado}</p><p>Capital: {item.CapitalAoa:N2} AOA</p><p>Prémio pago: {item.PremioAoa:N2} AOA</p><p>Período: {item.DataInicio:yyyy-MM-dd} a {item.DataFim:yyyy-MM-dd}</p><p>Hash das condições: {item.HashDocumento}</p><p>Documento demonstrativo. Pagamento simulado.</p></body></html>";
        return Content(html, "text/html; charset=utf-8");
    }

    [HttpGet("{id:guid}/indicador"), Authorize(Roles = "Cliente")]
    public async Task<IActionResult> Indicador(Guid id, CancellationToken ct)
    {
        var farmer = await AgricultorActual(ct);
        var policy = await db.Set<Apolice>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.AgricultorId == farmer, ct);
        if (policy is null) return NotFound();
        var product = await db.Set<Produto>().AsNoTracking().SingleAsync(x => x.Id == policy.ProdutoId, ct);
        var observations = await db.Set<ObservacaoClimatica>().AsNoTracking()
            .Where(x => x.ParcelaId == policy.ParcelaId && x.InicioPeriodo >= policy.JanelaInicio.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc) && x.InicioPeriodo < policy.JanelaFim.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc) && x.Indicador == "PRECTOTCORR")
            .ToListAsync(ct);
        var days = observations.Select(x => new DiaObservado(DateOnly.FromDateTime(x.InicioPeriodo.UtcDateTime), x.EstadoFinalizacao == EstadoFinalizacaoEnum.Final ? x.Valor : null));
        var result = CalculadoraAcumulado.Calcular(policy.JanelaInicio, policy.JanelaFim, days);
        return Ok(new
        {
            apoliceId = id,
            acumuladoMm = result.Valida ? result.AcumuladoMm : (decimal?)null,
            diasEsperados = result.DiasEsperados,
            diasValidos = result.DiasValidos,
            limiares = JsonDocument.Parse(product.RegrasJson).RootElement,
            estadoDado = result.Valida ? "Completo" : "Bloqueado",
            aviso = "Indicador preliminar. Nenhuma previsão liquida um sinistro."
        });
    }

    private async Task<Guid?> AgricultorActual(CancellationToken ct)
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(claim, out var id) ? await db.Set<Utilizador>().Where(x => x.Id == id).Select(x => x.AgricultorId).SingleOrDefaultAsync(ct) : null;
    }
}

public sealed record AceitarPedido(string VersaoCondicoes, bool Aceita);
