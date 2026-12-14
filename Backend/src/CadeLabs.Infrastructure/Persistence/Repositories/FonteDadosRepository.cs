using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class FonteDadosRepository(AppDbContext context) : IFonteDadosRepository
{
    public async Task<IReadOnlyList<FonteDados>> ListAsync(CancellationToken ct) =>
        await context.FontesDados.AsNoTracking().OrderBy(f => f.Papel).ThenBy(f => f.Nome).ToListAsync(ct);

    public Task<FonteDados?> GetByIdAsync(Guid id, CancellationToken ct) =>
        context.FontesDados.FirstOrDefaultAsync(f => f.Id == id, ct);

    public Task<FonteDados?> GetByCodigoAsync(string codigo, CancellationToken ct) =>
        context.FontesDados.AsNoTracking().FirstOrDefaultAsync(f => f.Codigo.ToUpper() == codigo.ToUpper(), ct);

    public async Task AddAsync(FonteDados fonte, CancellationToken ct) => await context.FontesDados.AddAsync(fonte, ct);
}
