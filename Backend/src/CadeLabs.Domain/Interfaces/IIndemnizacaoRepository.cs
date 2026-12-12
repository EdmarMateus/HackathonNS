using CadeLabs.Domain.Entities;

namespace CadeLabs.Domain.Interfaces;

public interface IIndemnizacaoRepository
{
    Task<Indemnizacao?> GetByApoliceAsync(Guid apoliceId, CancellationToken ct);
    Task AddAsync(Indemnizacao indemnizacao, CancellationToken ct);
}
