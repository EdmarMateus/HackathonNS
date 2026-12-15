using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class SegredoSistemaRepository(AppDbContext context) : ISegredoSistemaRepository
{
    public Task<SegredoSistema?> GetByNomeAsync(string nome, CancellationToken ct) =>
        context.SegredosSistema.AsNoTracking().FirstOrDefaultAsync(s => s.Nome == nome, ct);

    public async Task AddAsync(SegredoSistema segredo, CancellationToken ct) => await context.SegredosSistema.AddAsync(segredo, ct);

    public async Task DefinirAsync(string nome, string valor, CancellationToken ct)
    {
        var existente = await context.SegredosSistema.FirstOrDefaultAsync(s => s.Nome == nome, ct);
        if (existente is null)
            await context.SegredosSistema.AddAsync(new SegredoSistema { Nome = nome, Valor = valor }, ct);
        else
        {
            existente.Valor = valor;
            existente.UpdatedAt = DateTime.UtcNow;
        }
    }
}
