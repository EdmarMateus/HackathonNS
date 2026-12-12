using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Interfaces;

public interface IProdutoSeguroRepository
{
    Task<IReadOnlyList<ProdutoSeguro>> ListAsync(CancellationToken ct);
    Task<ProdutoSeguro?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<ProdutoSeguro?> GetActiveByCulturaAsync(Cultura cultura, CancellationToken ct);
    /// <summary>Com tracking, para alterar (só o próprio produto, sem fases).</summary>
    Task<ProdutoSeguro?> GetForUpdateAsync(Guid id, CancellationToken ct);
    /// <summary>Todas as versões do mesmo produto raiz, da mais recente para a mais antiga.</summary>
    Task<IReadOnlyList<ProdutoSeguro>> ListVersoesAsync(Guid raizId, CancellationToken ct);
    /// <summary>Apólices activas por versão de produto.</summary>
    Task<IReadOnlyDictionary<Guid, int>> CountApolicesActivasAsync(CancellationToken ct);
    Task AddAsync(ProdutoSeguro produto, CancellationToken ct);
}
