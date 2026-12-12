using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class ProdutoSeguroRepository(AppDbContext context) : IProdutoSeguroRepository
{
    public async Task<IReadOnlyList<ProdutoSeguro>> ListAsync(CancellationToken ct) =>
        await context.ProdutosSeguro.AsNoTracking()
            .Include(p => p.Fases.OrderBy(f => f.DiaInicio))
            .OrderBy(p => p.Nome)
            .ToListAsync(ct);

    public Task<ProdutoSeguro?> GetByIdAsync(Guid id, CancellationToken ct) =>
        context.ProdutosSeguro.AsNoTracking()
            .Include(p => p.Fases.OrderBy(f => f.DiaInicio))
            .FirstOrDefaultAsync(p => p.Id == id, ct);

    public Task<ProdutoSeguro?> GetActiveByCulturaAsync(Cultura cultura, CancellationToken ct) =>
        context.ProdutosSeguro.AsNoTracking()
            .Include(p => p.Fases.OrderBy(f => f.DiaInicio))
            .Where(p => p.Cultura == cultura && p.Activo)
            .OrderBy(p => p.Nome)
            .FirstOrDefaultAsync(ct);
}
