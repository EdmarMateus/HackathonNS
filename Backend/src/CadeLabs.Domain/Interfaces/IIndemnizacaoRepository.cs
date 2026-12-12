using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Interfaces;

public interface IIndemnizacaoRepository
{
    Task<Indemnizacao?> GetByApoliceAsync(Guid apoliceId, CancellationToken ct);
    Task<IReadOnlyList<(Indemnizacao Indemnizacao, string NumeroApolice)>> ListRecentesAsync(int limite, CancellationToken ct);
    Task<IReadOnlyDictionary<EstadoIndemnizacao, decimal>> SumByEstadoAsync(CancellationToken ct);
    Task AddAsync(Indemnizacao indemnizacao, CancellationToken ct);
}
