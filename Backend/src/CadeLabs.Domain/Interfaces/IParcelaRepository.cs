using CadeLabs.Domain.Entities;

namespace CadeLabs.Domain.Interfaces;

public interface IParcelaRepository
{
    Task<Parcela?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Parcela>> ListAsync(Guid? fazendaId, CancellationToken ct);
    /// <summary>Parcelas das fazendas de um agricultor (carteira do Cliente).</summary>
    Task<IReadOnlyList<Parcela>> ListByAgricultorAsync(Guid agricultorId, CancellationToken ct);
    Task<bool> ExistsByNomeAsync(Guid fazendaId, string nome, CancellationToken ct);
    Task<decimal> SumAreaByFazendaAsync(Guid fazendaId, CancellationToken ct);
    Task AddAsync(Parcela parcela, CancellationToken ct);
}
