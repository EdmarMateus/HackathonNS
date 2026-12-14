using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class FicheiroRecebidoRepository(AppDbContext context) : IFicheiroRecebidoRepository
{
    public Task<bool> ExistsByHashAsync(string hash, CancellationToken ct) =>
        context.FicheirosRecebidos.AnyAsync(f => f.Hash == hash, ct);

    public Task<FicheiroRecebido?> GetByHashAsync(string hash, CancellationToken ct) =>
        context.FicheirosRecebidos.AsNoTracking().FirstOrDefaultAsync(f => f.Hash == hash, ct);

    public async Task AddAsync(FicheiroRecebido ficheiro, CancellationToken ct) =>
        await context.FicheirosRecebidos.AddAsync(ficheiro, ct);
}
