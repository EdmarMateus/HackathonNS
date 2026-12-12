using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class AvaliacaoFaseRepository(AppDbContext context) : IAvaliacaoFaseRepository
{
    public async Task<IReadOnlyList<AvaliacaoFase>> ListByApoliceAsync(Guid apoliceId, CancellationToken ct) =>
        await context.AvaliacoesFase.Where(a => a.ApoliceId == apoliceId).ToListAsync(ct);

    public async Task AddAsync(AvaliacaoFase avaliacao, CancellationToken ct) =>
        await context.AvaliacoesFase.AddAsync(avaliacao, ct);
}
