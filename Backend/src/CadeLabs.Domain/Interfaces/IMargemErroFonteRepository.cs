using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Interfaces;

public interface IMargemErroFonteRepository
{
    Task<MargemErroFonte?> GetByIdAsync(Guid id, CancellationToken ct);
    /// <summary>A linha mais recente desta fonte nesta região, se houver.</summary>
    Task<MargemErroFonte?> GetUltimaAsync(Guid fonteDadosId, RegiaoClimatica regiao, CancellationToken ct);
    Task<IReadOnlyList<MargemErroFonte>> ListByFonteAsync(Guid fonteDadosId, CancellationToken ct);
    Task AddAsync(MargemErroFonte margem, CancellationToken ct);
}
