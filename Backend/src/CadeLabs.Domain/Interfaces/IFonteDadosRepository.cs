using CadeLabs.Domain.Entities;

namespace CadeLabs.Domain.Interfaces;

public interface IFonteDadosRepository
{
    Task<IReadOnlyList<FonteDados>> ListAsync(CancellationToken ct);
    Task<FonteDados?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<FonteDados?> GetByCodigoAsync(string codigo, CancellationToken ct);
    Task AddAsync(FonteDados fonte, CancellationToken ct);
}
