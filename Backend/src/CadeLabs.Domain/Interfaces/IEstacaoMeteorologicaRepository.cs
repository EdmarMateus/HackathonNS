using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Interfaces;

public interface IEstacaoMeteorologicaRepository
{
    Task<EstacaoMeteorologica?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<EstacaoMeteorologica?> GetByNomeAsync(string nome, CancellationToken ct);
    Task<IReadOnlyList<EstacaoMeteorologica>> ListAsync(CancellationToken ct);
    Task<IReadOnlyList<EstacaoMeteorologica>> ListByProvinciaAsync(Provincia provincia, CancellationToken ct);
}
