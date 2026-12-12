using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class IndemnizacaoRepository(AppDbContext context) : IIndemnizacaoRepository
{
    public Task<Indemnizacao?> GetByApoliceAsync(Guid apoliceId, CancellationToken ct) =>
        context.Indemnizacoes.FirstOrDefaultAsync(i => i.ApoliceId == apoliceId, ct);

    public async Task<IReadOnlyList<(Indemnizacao Indemnizacao, string NumeroApolice)>> ListRecentesAsync(int limite, CancellationToken ct) =>
        (await (from i in context.Indemnizacoes.AsNoTracking()
                join a in context.Apolices on i.ApoliceId equals a.Id
                orderby i.CalculadaEm descending
                select new { i, a.Numero }).Take(limite).ToListAsync(ct))
        .Select(x => (x.i, x.Numero)).ToList();

    public async Task<IReadOnlyDictionary<EstadoIndemnizacao, decimal>> SumByEstadoAsync(CancellationToken ct) =>
        await context.Indemnizacoes.GroupBy(i => i.Estado)
            .Select(g => new { g.Key, Total = g.Sum(i => i.ValorCalculado) })
            .ToDictionaryAsync(x => x.Key, x => x.Total, ct);

    public Task<Indemnizacao?> GetByIdAsync(Guid id, CancellationToken ct) =>
        context.Indemnizacoes.FirstOrDefaultAsync(i => i.Id == id, ct);

    public async Task<IReadOnlyList<IndemnizacaoResumo>> ListAsync(
        EstadoIndemnizacao? estado, Guid? apoliceId, Guid? agricultorId, CancellationToken ct)
    {
        var q = from i in context.Indemnizacoes.AsNoTracking()
                join a in context.Apolices on i.ApoliceId equals a.Id
                join p in context.Parcelas on a.ParcelaId equals p.Id
                join f in context.Fazendas on p.FazendaId equals f.Id
                join ag in context.Agricultores on f.AgricultorId equals ag.Id
                select new { i, a.Numero, AgricultorId = ag.Id, ag.Nome };
        if (estado is not null) q = q.Where(x => x.i.Estado == estado);
        if (apoliceId is not null) q = q.Where(x => x.i.ApoliceId == apoliceId);
        if (agricultorId is not null) q = q.Where(x => x.AgricultorId == agricultorId);
        return (await q.OrderByDescending(x => x.i.CalculadaEm).Take(500).ToListAsync(ct))
            .Select(x => new IndemnizacaoResumo(x.i, x.i.ApoliceId, x.Numero, x.AgricultorId, x.Nome)).ToList();
    }

    public async Task AddAsync(Indemnizacao indemnizacao, CancellationToken ct) =>
        await context.Indemnizacoes.AddAsync(indemnizacao, ct);
}
