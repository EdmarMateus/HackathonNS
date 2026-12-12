using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Interfaces;

public interface IProdutoSeguroRepository
{
    Task<IReadOnlyList<ProdutoSeguro>> ListAsync(CancellationToken ct);
    Task<ProdutoSeguro?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<ProdutoSeguro?> GetActiveByCulturaAsync(Cultura cultura, CancellationToken ct);
}
