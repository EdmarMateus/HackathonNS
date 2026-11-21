using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Api.Controllers;

[ApiController, Authorize, Route("api/v1/painel")]
public sealed class PainelController(AppDbContext db) : ControllerBase
{
    [Authorize(Roles = "Gestor"), HttpGet("resumo")]
    public async Task<IActionResult> Resumo(CancellationToken ct) => Ok(new
    {
        agricultores = await db.Set<Agricultor>().CountAsync(ct),
        parcelas = await db.Set<Parcela>().CountAsync(ct),
        campanhas = await db.Set<Campanha>().CountAsync(ct),
        produtosAprovados = await db.Set<Produto>().CountAsync(x => x.Estado == EstadoProdutoEnum.Aprovado, ct),
        apolicesActivas = await db.Set<Apolice>().CountAsync(x => x.Estado == EstadoApoliceEnum.Activa, ct),
        sinistrosEmAnalise = await db.Set<Sinistro>().CountAsync(x => x.Estado == EstadoSinistroEnum.EmAnalise, ct),
        pagamentosPendentes = await db.Set<Pagamento>().CountAsync(x => x.Estado == EstadoPagamentoEnum.Pendente, ct)
    });

    [HttpGet("alertas"), Authorize(Roles = "Gestor,Operador")]
    public async Task<IActionResult> Alertas(CancellationToken ct)
    {
        var queue = await db.Set<Sinistro>().AsNoTracking().Where(x => x.Estado == EstadoSinistroEnum.EmAnalise).Select(x => new { tipo = "SinistroEmAnalise", x.Id, x.RegistadoEm }).ToListAsync(ct);
        var pending = await db.Set<ObservacaoClimatica>().AsNoTracking().CountAsync(x => x.EstadoFinalizacao == EstadoFinalizacaoEnum.Preliminar, ct);
        var unknown = await db.Set<ObservacaoClimatica>().AsNoTracking().CountAsync(x => x.Valor == null, ct);
        return Ok(new { alertas = queue, observacoesPreliminares = pending, observacoesAusentes = unknown });
    }
}

[ApiController, Authorize(Roles = "Gestor"), Route("api/v1/auditoria")]
public sealed class AuditoriaController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar([FromQuery] string? recurso, [FromQuery] Guid? id, CancellationToken ct)
    {
        var q = db.Set<RegistoAuditoria>().AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(recurso)) q = q.Where(x => x.TipoRecurso == recurso);
        if (id is not null) q = q.Where(x => x.RecursoId == id);
        return Ok(await q.OrderByDescending(x => x.OcorridoEm).Take(500).ToListAsync(ct));
    }
}

[ApiController, Authorize(Roles = "Gestor"), Route("api/v1/relatorios")]
public sealed class RelatorioController(AppDbContext db) : ControllerBase
{
    [HttpGet("risco-de-base")]
    public async Task<IActionResult> RiscoDeBase(CancellationToken ct)
    {
        var claims = await db.Set<Sinistro>().AsNoTracking().CountAsync(ct);
        return Ok(new
        {
            titulo = "Relatório demonstrativo de risco de base",
            dadosFicticios = true,
            metodologia = "Não existem perdas observadas de produção integradas; nenhum indicador de risco de base é estimado a partir de dados reais.",
            sinistrosRegistados = claims,
            perdasFicticias = Array.Empty<object>(),
            limitacao = "Adicionar perdas com rótulo FICTÍCIO e uma fonte de produtividade antes de calcular métricas de backtest."
        });
    }
}
