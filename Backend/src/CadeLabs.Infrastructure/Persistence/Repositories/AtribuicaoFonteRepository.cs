using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class AtribuicaoFonteRepository(AppDbContext context) : IAtribuicaoFonteRepository
{
    public async Task<IReadOnlyList<AtribuicaoFonte>> ListAsync(CancellationToken ct) =>
        await context.AtribuicoesFonte.AsNoTracking().ToListAsync(ct);
}
