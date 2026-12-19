using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class ParcelaCulturaRepository(AppDbContext context) : IParcelaCulturaRepository
{
    public Task<ParcelaCultura?> GetByIdAsync(Guid id, CancellationToken ct) =>
        context.ParcelaCulturas.FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task<IReadOnlyList<ParcelaCultura>> ListByParcelasAsync(IReadOnlyCollection<Guid> parcelaIds, string? campanha, CancellationToken ct)
    {
        var ids = parcelaIds.ToArray();
        var query = context.ParcelaCulturas.Where(x => ids.Contains(x.ParcelaId));
        if (campanha is not null)
            query = query.Where(x => x.Campanha == campanha);
        return await query.OrderBy(x => x.Campanha).ThenByDescending(x => x.PercentagemArea).ToListAsync(ct);
    }

    public async Task<IReadOnlySet<Guid>> ComApoliceAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct)
    {
        var arr = ids.ToArray();
        var usados = await context.Apolices.AsNoTracking()
            .Where(a => a.ParcelaCulturaId != null && arr.Contains(a.ParcelaCulturaId.Value) && a.Estado != EstadoApolice.Recusada && a.Estado != EstadoApolice.Arquivada)
            .Select(a => a.ParcelaCulturaId!.Value)
            .Distinct()
            .ToListAsync(ct);
        return usados.ToHashSet();
    }

    public async Task AddAsync(ParcelaCultura item, CancellationToken ct) => await context.ParcelaCulturas.AddAsync(item, ct);

    public void Remove(ParcelaCultura item) => context.ParcelaCulturas.Remove(item);
}
