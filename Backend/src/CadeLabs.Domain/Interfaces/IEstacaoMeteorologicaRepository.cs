using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Interfaces;

public interface IEstacaoMeteorologicaRepository
{
    Task<IReadOnlyList<EstacaoMeteorologica>> ListAsync(CancellationToken ct);
    Task<IReadOnlyList<EstacaoMeteorologica>> ListByProvinciaAsync(Provincia provincia, CancellationToken ct);
}
