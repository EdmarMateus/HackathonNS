using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class SegredoSistemaRepository(AppDbContext context) : ISegredoSistemaRepository
{
    public Task<SegredoSistema?> GetByNomeAsync(string nome, CancellationToken ct) =>
        context.SegredosSistema.AsNoTracking().FirstOrDefaultAsync(s => s.Nome == nome, ct);

    public async Task AddAsync(SegredoSistema segredo, CancellationToken ct) => await context.SegredosSistema.AddAsync(segredo, ct);
}
