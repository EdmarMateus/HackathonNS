using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Interfaces;

public record IndemnizacaoResumo(Indemnizacao Indemnizacao, Guid ApoliceId, string NumeroApolice, Guid AgricultorId, string AgricultorNome);

public interface IIndemnizacaoRepository
{
    Task<Indemnizacao?> GetByApoliceAsync(Guid apoliceId, CancellationToken ct);
    Task<IReadOnlyList<(Indemnizacao Indemnizacao, string NumeroApolice)>> ListRecentesAsync(int limite, CancellationToken ct);
    Task<IReadOnlyDictionary<EstadoIndemnizacao, decimal>> SumByEstadoAsync(CancellationToken ct);
    /// <summary>Com tracking.</summary>
    Task<Indemnizacao?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<IndemnizacaoResumo>> ListAsync(EstadoIndemnizacao? estado, Guid? apoliceId, Guid? agricultorId, CancellationToken ct);
    Task AddAsync(Indemnizacao indemnizacao, CancellationToken ct);
}
