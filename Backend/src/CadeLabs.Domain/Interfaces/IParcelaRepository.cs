using CadeLabs.Domain.Entities;

namespace CadeLabs.Domain.Interfaces;

public interface IParcelaRepository
{
    Task<Parcela?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Parcela>> ListAsync(Guid? fazendaId, CancellationToken ct);
    Task<bool> ExistsByNomeAsync(Guid fazendaId, string nome, CancellationToken ct);
    Task<decimal> SumAreaByFazendaAsync(Guid fazendaId, CancellationToken ct);
    Task AddAsync(Parcela parcela, CancellationToken ct);
}
