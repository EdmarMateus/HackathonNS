using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Interfaces;

public interface IMissaoRepository
{
    Task<Missao?> GetByIdAsync(Guid id, CancellationToken ct);
    /// <summary>Mais recentes primeiro; filtros nulos não filtram.</summary>
    Task<IReadOnlyList<Missao>> ListAsync(Guid? inspectorId, EstadoMissao? estado, TipoMissao? tipo, Guid? parcelaId, int limite,
        CancellationToken ct);
    Task AddAsync(Missao missao, CancellationToken ct);
}
