using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class EstacaoMeteorologicaRepository(AppDbContext context) : IEstacaoMeteorologicaRepository
{
    public async Task<IReadOnlyList<EstacaoMeteorologica>> ListAsync(CancellationToken ct) =>
        await context.EstacoesMeteorologicas.AsNoTracking().OrderBy(e => e.Nome).ToListAsync(ct);

    public async Task<IReadOnlyList<EstacaoMeteorologica>> ListByProvinciaAsync(Provincia provincia, CancellationToken ct) =>
        await context.EstacoesMeteorologicas.AsNoTracking()
            .Where(e => e.Provincia == provincia)
            .OrderBy(e => e.Nome)
            .ToListAsync(ct);
}
