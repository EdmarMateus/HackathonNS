using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class IndemnizacaoRepository(AppDbContext context) : IIndemnizacaoRepository
{
    public Task<Indemnizacao?> GetByApoliceAsync(Guid apoliceId, CancellationToken ct) =>
        context.Indemnizacoes.FirstOrDefaultAsync(i => i.ApoliceId == apoliceId, ct);

    public async Task AddAsync(Indemnizacao indemnizacao, CancellationToken ct) =>
        await context.Indemnizacoes.AddAsync(indemnizacao, ct);
}
