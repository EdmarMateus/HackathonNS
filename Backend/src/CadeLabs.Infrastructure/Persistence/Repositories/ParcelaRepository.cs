using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class ParcelaRepository(AppDbContext context) : IParcelaRepository
{
    public Task<Parcela?> GetByIdAsync(Guid id, CancellationToken ct) =>
        context.Parcelas.FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<IReadOnlyList<Parcela>> ListAsync(Guid? fazendaId, CancellationToken ct)
    {
        var query = context.Parcelas.AsNoTracking();
        if (fazendaId is not null)
            query = query.Where(p => p.FazendaId == fazendaId);
        return await query.OrderBy(p => p.Nome).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Parcela>> ListByAgricultorAsync(Guid agricultorId, CancellationToken ct)
    {
        var fazendas = context.Fazendas.Where(f => f.AgricultorId == agricultorId).Select(f => f.Id);
        return await context.Parcelas.AsNoTracking().Where(p => fazendas.Contains(p.FazendaId)).OrderBy(p => p.Nome).ToListAsync(ct);
    }

    public Task<bool> ExistsByNomeAsync(Guid fazendaId, string nome, CancellationToken ct) =>
        context.Parcelas.AnyAsync(p => p.FazendaId == fazendaId && p.Nome == nome, ct);

    public async Task<decimal> SumAreaByFazendaAsync(Guid fazendaId, CancellationToken ct) =>
        await context.Parcelas
            .Where(p => p.FazendaId == fazendaId)
            .SumAsync(p => p.AreaHectares, ct);

    public async Task AddAsync(Parcela parcela, CancellationToken ct) =>
        await context.Parcelas.AddAsync(parcela, ct);
}
