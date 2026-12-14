using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Interfaces;

public interface IAtribuicaoFonteRepository
{
    Task<IReadOnlyList<AtribuicaoFonte>> ListAsync(CancellationToken ct);
    /// <summary>Com tracking: as alterações gravam-se no SaveChanges.</summary>
    Task<AtribuicaoFonte?> GetByIdAsync(Guid id, CancellationToken ct);
    Task AddAsync(AtribuicaoFonte atribuicao, CancellationToken ct);
    Task<bool> ExistsAsync(Provincia provincia, Guid fonteDadosId, PapelFonte papel, CancellationToken ct);
}
