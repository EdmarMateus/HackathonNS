using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class AtribuicaoFonteRepository(AppDbContext context) : IAtribuicaoFonteRepository
{
    public async Task AddAsync(AtribuicaoFonte atribuicao, CancellationToken ct) => await context.AtribuicoesFonte.AddAsync(atribuicao, ct);

    public async Task<IReadOnlyList<AtribuicaoFonte>> ListAsync(CancellationToken ct) =>
        await context.AtribuicoesFonte.AsNoTracking().ToListAsync(ct);

    public Task<AtribuicaoFonte?> GetByIdAsync(Guid id, CancellationToken ct) =>
        context.AtribuicoesFonte.FirstOrDefaultAsync(a => a.Id == id, ct);

    public Task<bool> ExistsAsync(Provincia provincia, Guid fonteDadosId, PapelFonte papel, CancellationToken ct) =>
        context.AtribuicoesFonte.AnyAsync(a => a.Provincia == provincia && a.FonteDadosId == fonteDadosId && a.Papel == papel, ct);
}
