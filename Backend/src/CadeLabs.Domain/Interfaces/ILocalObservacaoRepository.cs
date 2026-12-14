using CadeLabs.Domain.Entities;

namespace CadeLabs.Domain.Interfaces;

public interface ILocalObservacaoRepository
{
    Task<LocalObservacao?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<LocalObservacao?> GetByCodigoAsync(string codigo, CancellationToken ct);
}
