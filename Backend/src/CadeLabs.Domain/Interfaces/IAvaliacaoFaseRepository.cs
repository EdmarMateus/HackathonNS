using CadeLabs.Domain.Entities;

namespace CadeLabs.Domain.Interfaces;

public interface IAvaliacaoFaseRepository
{
    Task<IReadOnlyList<AvaliacaoFase>> ListByApoliceAsync(Guid apoliceId, CancellationToken ct);
    Task AddAsync(AvaliacaoFase avaliacao, CancellationToken ct);
}
