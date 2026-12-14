using CadeLabs.Domain.Entities;

namespace CadeLabs.Domain.Interfaces;

public interface IVersaoConjuntoDadosRepository
{
    Task<VersaoConjuntoDados?> GetAsync(Guid fonteDadosId, string versao, CancellationToken ct);
    Task<IReadOnlyList<VersaoConjuntoDados>> ListByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct);
    Task AddAsync(VersaoConjuntoDados versao, CancellationToken ct);
}
