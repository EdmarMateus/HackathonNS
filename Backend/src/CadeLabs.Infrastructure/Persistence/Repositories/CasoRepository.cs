using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class CasoRepository(AppDbContext context) : ICasoRepository
{
    public Task<Caso?> GetByIdAsync(Guid id, CancellationToken ct) =>
        context.Casos.FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task<CasoResumo?> GetResumoAsync(Guid id, CancellationToken ct) =>
        (await ResumosAsync(context.Casos.AsNoTracking().Where(c => c.Id == id), ct)).FirstOrDefault();

    public async Task<IReadOnlyList<CasoResumo>> ListAsync(
        EstadoCaso? estado, TipoCaso? tipo, PrioridadeCaso? prioridade, Guid? agricultorId, CancellationToken ct)
    {
        var q = context.Casos.AsNoTracking();
        if (estado is not null) q = q.Where(c => c.Estado == estado);
        if (tipo is not null) q = q.Where(c => c.Tipo == tipo);
        if (prioridade is not null) q = q.Where(c => c.Prioridade == prioridade);
        if (agricultorId is not null) q = q.Where(c => c.AgricultorId == agricultorId);
        return await ResumosAsync(q.OrderByDescending(c => c.Sequencia).Take(500), ct);
    }

    public async Task<IReadOnlyList<Caso>> ListAbertosByApoliceAsync(Guid apoliceId, CancellationToken ct)
    {
        var naBd = await context.Casos.Where(c => c.ApoliceId == apoliceId && c.Estado != EstadoCaso.Concluido).ToListAsync(ct);
        var porGravar = context.Casos.Local.Where(c => c.ApoliceId == apoliceId && c.Estado != EstadoCaso.Concluido
                                                       && context.Entry(c).State == EntityState.Added);
        return naBd.Concat(porGravar).DistinctBy(c => c.Id).ToList();
    }

    public async Task<IReadOnlyList<CasoEvento>> ListEventosAsync(Guid casoId, CancellationToken ct) =>
        await context.CasoEventos.AsNoTracking().Where(e => e.CasoId == casoId).OrderBy(e => e.Em).ToListAsync(ct);

    public async Task<IReadOnlyDictionary<TipoCaso, int>> CountAbertosPorTipoAsync(CancellationToken ct) =>
        await context.Casos.AsNoTracking()
            .Where(c => c.Estado != EstadoCaso.Concluido)
            .GroupBy(c => c.Tipo)
            .Select(g => new { g.Key, Total = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Total, ct);

    public async Task<int> ProximaSequenciaAsync(CancellationToken ct)
    {
        // A1: o número sai do contador sem condições de corrida (sequencias_referencia), com o piso no maior já gravado.
        var naBd = await context.Casos.MaxAsync(c => (int?)c.Sequencia, ct) ?? 0;
        var local = context.Casos.Local.Select(c => c.Sequencia).DefaultIfEmpty(0).Max();
        return (int)await ReferenciasLegiveis.ProximoAsync(context, context.Contadores, Domain.Regras.FormatoReferencia.Caso.Tipo, 0,
            Math.Max(naBd, local), ct);
    }

    public async Task AddAsync(Caso caso, CancellationToken ct) => await context.Casos.AddAsync(caso, ct);

    public async Task AddEventoAsync(CasoEvento evento, CancellationToken ct) => await context.CasoEventos.AddAsync(evento, ct);

    /// <summary>Filtra primeiro (na BD), junta nomes e números e só depois monta o resumo em memória.</summary>
    private async Task<IReadOnlyList<CasoResumo>> ResumosAsync(IQueryable<Caso> casos, CancellationToken ct)
    {
        var linhas = await (from c in casos
                            join ag in context.Agricultores on c.AgricultorId equals ag.Id
                            join a in context.Apolices on c.ApoliceId equals a.Id into apolices
                            from a in apolices.DefaultIfEmpty()
                            select new { Caso = c, AgricultorNome = ag.Nome, Numero = a == null ? null : a.Numero })
            .ToListAsync(ct);
        return linhas.OrderByDescending(x => x.Caso.Sequencia)
            .Select(x => new CasoResumo(x.Caso, x.AgricultorNome, x.Numero)).ToList();
    }
}
