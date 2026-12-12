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

    public async Task AddAsync(Indemnizacao indemnizacao, CancellationToken ct) =>
        await context.Indemnizacoes.AddAsync(indemnizacao, ct);
}
