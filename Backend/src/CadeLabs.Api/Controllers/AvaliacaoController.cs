using System.Security.Claims;
using System.Security.Cryptography;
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

[ApiController, Authorize(Roles = "Gestor"), Route("api/v1/avaliacoes")]
public sealed class AvaliacaoController(AppDbContext db) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Avaliar(AvaliarPedido p, CancellationToken ct)
    {
        var policy = await db.Set<Apolice>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == p.ApoliceId, ct);
        if (policy is null) return NotFound();
        var reference = p.DataReferencia ?? DateOnly.FromDateTime(DateTime.UtcNow);
        if (policy.JanelaFim > reference) return UnprocessableEntity(new { estado = "Bloqueado", motivo = "A janela ainda não fechou na data de referência; previsões não liquidam." });
        return await AvaliarApolice(policy, reference, ct);
    }

    [HttpPost("fechar-janelas")]
    public async Task<IActionResult> FecharJanelas(FecharJanelasPedido? p, CancellationToken ct)
    {
        var reference = p?.DataReferencia ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var policies = await db.Set<Apolice>().AsNoTracking().Where(x => x.JanelaFim <= reference && x.Estado == EstadoApoliceEnum.Activa).ToListAsync(ct);
        var results = new List<object>();
        foreach (var policy in policies)
        {
            if (await db.Set<Sinistro>().AnyAsync(x => x.ApoliceId == policy.Id, ct)) continue;
            var response = await AvaliarApolice(policy, reference, ct);
            results.Add(new { apoliceId = policy.Id, statusCode = response is ObjectResult obj ? obj.StatusCode : 200 });
        }
        return Ok(new { dataReferencia = reference, avaliadas = results.Count, resultados = results });
    }

    private async Task<IActionResult> AvaliarApolice(Apolice policy, DateOnly reference, CancellationToken ct)
    {
        var product = await db.Set<Produto>().AsNoTracking().SingleAsync(x => x.Id == policy.ProdutoId, ct);
        var rules = JsonSerializer.Deserialize<RegrasCobertura>(product.RegrasJson);
        if (rules is null) return StatusCode(500, new { codigo = "REGRAS_INVALIDAS" });
        var rows = await db.Set<ObservacaoClimatica>().AsNoTracking().Where(x => x.ParcelaId == policy.ParcelaId &&
            x.Fonte == "NASA-POWER" && x.Indicador == "PRECTOTCORR" && x.EstadoFinalizacao == EstadoFinalizacaoEnum.Final &&
            x.InicioPeriodo >= policy.JanelaInicio.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc) &&
            x.InicioPeriodo < policy.JanelaFim.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)).OrderBy(x => x.InicioPeriodo).ToListAsync(ct);
        var days = rows.Select(x => new DiaObservado(DateOnly.FromDateTime(x.InicioPeriodo.UtcDateTime), x.Valor));
        var window = CalculadoraAcumulado.Calcular(policy.JanelaInicio, policy.JanelaFim, days);
        var outcome = MotorDeActivacao.Avaliar(rules, policy.CapitalAoa, window);
        if (outcome.Estado is EstadoAvaliacao.Bloqueado or EstadoAvaliacao.SemActivacao)
            return Ok(new
            {
                estado = outcome.Estado.ToString(),
                acumuladoMm = window.Valida ? window.AcumuladoMm : (decimal?)null,
                diasEsperados = window.DiasEsperados,
                diasValidos = window.DiasValidos,
                motivo = outcome.Motivo,
                sinistroId = (Guid?)null,
                pagamentoId = (Guid?)null
            });

        var start = new DateTimeOffset(policy.JanelaInicio.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
        var end = new DateTimeOffset(policy.JanelaFim.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
        var idem = $"auto:{policy.Id:N}:{start:yyyyMMdd}:{end:yyyyMMdd}";
        if (await db.Set<Sinistro>().AnyAsync(x => x.ChaveIdempotencia == idem || (x.ApoliceId == policy.Id && x.TipoRisco == product.TipoRisco && x.InicioPeriodo == start && x.FimPeriodo == end), ct))
            return Conflict(new { codigo = "SINISTRO_DUPLICADO", mensagem = "Esta janela já foi avaliada." });
        var evidence = new
        {
            fonte = "NASA POWER Daily API",
            indicador = "PRECTOTCORR",
            unidade = "mm/day",
            dadosFicticios = false,
            apoliceId = policy.Id,
            produtoId = product.Id,
            versaoRegras = policy.HashDocumento,
            janela = new { inicio = policy.JanelaInicio, fim = policy.JanelaFim, diasEsperados = window.DiasEsperados, diasValidos = window.DiasValidos },
            acumuladoMm = window.AcumuladoMm,
            resultado = outcome,
            regras = rules,
            observacoes = rows.Select(x => new { data = x.InicioPeriodo, x.Valor, x.Checksum, x.Fonte, x.VersaoDataset })
        };
        var evidenceJson = JsonSerializer.Serialize(evidence);
        var id = Guid.NewGuid(); var now = DateTimeOffset.UtcNow;
        var claim = Sinistro.Criar(id, policy.Id, product.TipoRisco,
            outcome.Estado == EstadoAvaliacao.RequerAnalise ? EstadoSinistroEnum.EmAnalise : EstadoSinistroEnum.Pago,
            Nivel(outcome.Nivel?.Fraccao ?? 0m), start, end, idem, window.AcumuladoMm, outcome.Motivo,
            evidenceJson, product.VersaoRegras,
            outcome.Estado is EstadoAvaliacao.Aprovado or EstadoAvaliacao.RequerAnalise ? outcome.Indemnizacao : null, now);
        db.Add(claim);
        Guid? paymentId = null;
        if (outcome.Estado == EstadoAvaliacao.Aprovado && outcome.Indemnizacao > 0)
        {
            var payment = Pagamento.Criar(Guid.NewGuid(), policy.Id, claim.Id, TipoPagamentoEnum.Indemnizacao,
                EstadoPagamentoEnum.Pago, $"indemnizacao:{claim.Id:N}", outcome.Indemnizacao,
                $"DEMO-{Guid.NewGuid():N}", now, now);
            paymentId = payment.Id; db.Add(payment); claim.MarcarPago();
            db.Add(Notificacao.Criar(Guid.NewGuid(), policy.AgricultorId, "email", "Sinistro aprovado",
                $"Indemnização simulada de {outcome.Indemnizacao:N2} AOA para a apólice {policy.Numero}.", EstadoNotificacaoEnum.Pendente, now));
        }
        Auditar.Registar(db, User, HttpContext, "AvaliacaoConcluida", "Sinistro", id,
            new { policy.Id, resultado = outcome.Estado.ToString(), window.AcumuladoMm, hashEvidencia = Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(evidenceJson))) });
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException) { return Conflict(new { codigo = "SINISTRO_DUPLICADO", mensagem = "Esta janela já foi registada." }); }
        return Ok(new
        {
            estado = outcome.Estado.ToString(),
            acumuladoMm = window.AcumuladoMm,
            diasEsperados = window.DiasEsperados,
            diasValidos = window.DiasValidos,
            nivel = outcome.Nivel?.Nome,
            indemnizacaoAoa = outcome.Indemnizacao,
            motivo = outcome.Motivo,
            sinistroId = claim.Id,
            pagamentoId = paymentId,
            evidenciaHash = Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(evidenceJson))).ToLowerInvariant()
        });
    }

    private static NivelSeveridadeEnum Nivel(decimal fraction) => fraction >= 1 ? NivelSeveridadeEnum.Cem : fraction >= .5m ? NivelSeveridadeEnum.Cinquenta : fraction >= .25m ? NivelSeveridadeEnum.VinteECinco : NivelSeveridadeEnum.SemActivacao;
}

public sealed record AvaliarPedido(Guid ApoliceId, DateOnly? DataReferencia);
public sealed record FecharJanelasPedido(DateOnly? DataReferencia);
