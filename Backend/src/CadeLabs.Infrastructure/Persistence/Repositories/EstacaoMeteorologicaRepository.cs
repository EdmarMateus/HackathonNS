using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class EstacaoMeteorologicaRepository(AppDbContext context) : IEstacaoMeteorologicaRepository
{
    public Task<EstacaoMeteorologica?> GetByIdAsync(Guid id, CancellationToken ct) =>
        context.EstacoesMeteorologicas.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id, ct);

    public Task<EstacaoMeteorologica?> GetByNomeAsync(string nome, CancellationToken ct) =>
        context.EstacoesMeteorologicas.AsNoTracking().FirstOrDefaultAsync(e => e.Nome == nome, ct);

    public async Task<IReadOnlyList<EstacaoMeteorologica>> ListAsync(CancellationToken ct) =>
        await context.EstacoesMeteorologicas.AsNoTracking().OrderBy(e => e.Nome).ToListAsync(ct);

    public async Task<IReadOnlyList<EstacaoMeteorologica>> ListByProvinciaAsync(Provincia provincia, CancellationToken ct) =>
        await context.EstacoesMeteorologicas.AsNoTracking()
            .Where(e => e.Provincia == provincia)
            .OrderBy(e => e.Nome)
            .ToListAsync(ct);

    public Task<EstacaoMeteorologica?> GetByCodigoAsync(string codigo, CancellationToken ct) =>
        context.EstacoesMeteorologicas.AsNoTracking().FirstOrDefaultAsync(e => e.Codigo == codigo, ct);

    public async Task<IReadOnlyList<EstacaoMeteorologica>> ListEstacoesAsync(CancellationToken ct) =>
        await context.EstacoesMeteorologicas.AsNoTracking()
            .Where(e => e.Tipo == TipoFonteChuva.Estacao)
            .OrderBy(e => e.Nome)
            .ToListAsync(ct);

    public Task<EstacaoMeteorologica?> GetForUpdateByCodigoAsync(string codigo, CancellationToken ct) =>
        context.EstacoesMeteorologicas.FirstOrDefaultAsync(e => e.Codigo == codigo, ct);

    public async Task AddAsync(EstacaoMeteorologica estacao, CancellationToken ct) =>
        await context.EstacoesMeteorologicas.AddAsync(estacao, ct);
}
