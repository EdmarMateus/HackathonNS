using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class LocalObservacaoRepository(AppDbContext context) : ILocalObservacaoRepository
{
    public Task<LocalObservacao?> GetByIdAsync(Guid id, CancellationToken ct) =>
        context.LocaisObservacao.AsNoTracking().FirstOrDefaultAsync(l => l.Id == id, ct);

    public Task<LocalObservacao?> GetByCodigoAsync(string codigo, CancellationToken ct) =>
        context.LocaisObservacao.AsNoTracking().FirstOrDefaultAsync(l => l.Codigo.ToUpper() == codigo.ToUpper(), ct);
}
