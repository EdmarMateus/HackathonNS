using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class LocalObservacaoRepository(AppDbContext context) : ILocalObservacaoRepository
{
    public Task<LocalObservacao?> GetByIdAsync(Guid id, CancellationToken ct) =>
        context.LocaisObservacao.FirstOrDefaultAsync(l => l.Id == id, ct);

    public async Task<IReadOnlyList<LocalObservacao>> ListAsync(CancellationToken ct) =>
        await context.LocaisObservacao.AsNoTracking().OrderBy(l => l.Codigo).ToListAsync(ct);

    public Task<LocalObservacao?> GetByCodigoAsync(string codigo, CancellationToken ct) =>
        context.LocaisObservacao.AsNoTracking().FirstOrDefaultAsync(l => l.Codigo.ToUpper() == codigo.ToUpper(), ct);

    public async Task<IReadOnlyList<LocalObservacao>> ListByRegiaoAsync(RegiaoClimatica regiao, CancellationToken ct) =>
        await context.LocaisObservacao.AsNoTracking().Where(l => l.Regiao == regiao).OrderBy(l => l.Codigo).ToListAsync(ct);

    public async Task AddAsync(LocalObservacao local, CancellationToken ct) =>
        await context.LocaisObservacao.AddAsync(local, ct);
}
