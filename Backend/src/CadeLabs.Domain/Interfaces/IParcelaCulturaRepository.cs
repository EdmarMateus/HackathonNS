using CadeLabs.Domain.Entities;

namespace CadeLabs.Domain.Interfaces;

public interface IParcelaCulturaRepository
{
    Task<ParcelaCultura?> GetByIdAsync(Guid id, CancellationToken ct);
    /// <summary>Culturas das parcelas (todas as campanhas se <paramref name="campanha"/> for nula), com tracking.</summary>
    Task<IReadOnlyList<ParcelaCultura>> ListByParcelasAsync(IReadOnlyCollection<Guid> parcelaIds, string? campanha, CancellationToken ct);
    /// <summary>Ids das ParcelaCultura que já têm apólice (não recusada).</summary>
    Task<IReadOnlySet<Guid>> ComApoliceAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct);
    Task AddAsync(ParcelaCultura item, CancellationToken ct);
    void Remove(ParcelaCultura item);
}
