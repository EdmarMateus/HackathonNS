using CadeLabs.Domain.Entities;

namespace CadeLabs.Domain.Interfaces;

public interface ILoteImportacaoRepository
{
    /// <summary>Com tracking (o estado e o relatório mudam).</summary>
    Task<LoteImportacao?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<LoteImportacao?> GetByFonteEHashAsync(Guid fonteDadosId, string hashSha256, CancellationToken ct);
    Task<IReadOnlyList<LoteImportacao>> ListAsync(Guid? fonteDadosId, CancellationToken ct);
    Task AddAsync(LoteImportacao lote, CancellationToken ct);
}
