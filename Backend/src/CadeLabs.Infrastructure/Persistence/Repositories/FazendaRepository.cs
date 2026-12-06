using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class FazendaRepository(AppDbContext context) : IFazendaRepository
{
    public Task<Fazenda?> GetByIdAsync(Guid id, CancellationToken ct) =>
        context.Fazendas.FirstOrDefaultAsync(f => f.Id == id, ct);

    public async Task<IReadOnlyList<Fazenda>> ListAsync(Guid? agricultorId, CancellationToken ct)
    {
        var query = context.Fazendas.AsNoTracking();
        if (agricultorId is not null)
            query = query.Where(f => f.AgricultorId == agricultorId);
        return await query.OrderBy(f => f.Nome).ToListAsync(ct);
    }

    public Task<bool> ExistsByNomeAsync(Guid agricultorId, string nome, CancellationToken ct) =>
        context.Fazendas.AnyAsync(f => f.AgricultorId == agricultorId && f.Nome == nome, ct);

    public async Task AddAsync(Fazenda fazenda, CancellationToken ct) =>
        await context.Fazendas.AddAsync(fazenda, ct);
}
