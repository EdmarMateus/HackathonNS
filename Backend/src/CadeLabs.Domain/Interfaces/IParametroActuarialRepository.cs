using CadeLabs.Domain.Entities;

namespace CadeLabs.Domain.Interfaces;

public interface IParametroActuarialRepository
{
    /// <summary>Com tracking. O código não distingue maiúsculas.</summary>
    Task<ParametroActuarial?> GetByCodigoAsync(string codigo, CancellationToken ct);
    Task<IReadOnlyList<ParametroActuarial>> ListAsync(CancellationToken ct);
    Task AddAsync(ParametroActuarial parametro, CancellationToken ct);
}
