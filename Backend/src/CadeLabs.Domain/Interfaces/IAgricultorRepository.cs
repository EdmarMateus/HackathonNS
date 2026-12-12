using CadeLabs.Domain.Entities;

namespace CadeLabs.Domain.Interfaces;

public interface IAgricultorRepository
{
    Task<Agricultor?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Agricultor>> ListAsync(CancellationToken ct);
    Task<Agricultor?> GetByEmailAsync(string email, CancellationToken ct);
    Task<bool> ExistsByEmailAsync(string email, CancellationToken ct);
    Task<bool> ExistsByNifAsync(string nif, CancellationToken ct);
    Task AddAsync(Agricultor agricultor, CancellationToken ct);
}