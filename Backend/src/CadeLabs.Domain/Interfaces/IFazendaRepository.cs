using CadeLabs.Domain.Entities;

namespace CadeLabs.Domain.Interfaces;

public interface IFazendaRepository
{
    Task<Fazenda?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Fazenda>> ListAsync(Guid? agricultorId, CancellationToken ct);
    Task<bool> ExistsByNomeAsync(Guid agricultorId, string nome, CancellationToken ct);
    Task AddAsync(Fazenda fazenda, CancellationToken ct);
}
