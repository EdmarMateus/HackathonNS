using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Interfaces;

public interface ILocalObservacaoRepository
{
    Task<LocalObservacao?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<LocalObservacao?> GetByCodigoAsync(string codigo, CancellationToken ct);
    Task<IReadOnlyList<LocalObservacao>> ListByRegiaoAsync(RegiaoClimatica regiao, CancellationToken ct);
    Task AddAsync(LocalObservacao local, CancellationToken ct);
}
