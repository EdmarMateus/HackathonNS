using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Interfaces;

public interface IApoliceRepository
{
    Task<Apolice?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Apolice>> ListAsync(Guid? agricultorId, CancellationToken ct);
    Task<IReadOnlyList<Apolice>> ListActivasByEstacaoAsync(Guid estacaoId, CancellationToken ct);
    Task<IReadOnlyList<Apolice>> ListActivasByProvinciaAsync(Provincia provincia, CancellationToken ct);
    Task<IReadOnlyDictionary<EstadoApolice, int>> CountByEstadoAsync(CancellationToken ct);
    Task<Guid?> GetAgricultorIdAsync(Guid apoliceId, CancellationToken ct);
    Task AddAsync(Apolice apolice, CancellationToken ct);
}
