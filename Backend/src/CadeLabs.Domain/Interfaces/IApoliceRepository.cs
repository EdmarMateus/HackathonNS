using CadeLabs.Domain.Entities;

namespace CadeLabs.Domain.Interfaces;

public interface IApoliceRepository
{
    Task<Apolice?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Apolice>> ListAsync(Guid? agricultorId, CancellationToken ct);
    Task AddAsync(Apolice apolice, CancellationToken ct);
}
