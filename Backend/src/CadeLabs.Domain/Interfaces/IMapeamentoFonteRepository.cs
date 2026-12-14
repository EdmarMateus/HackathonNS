using CadeLabs.Domain.Entities;

namespace CadeLabs.Domain.Interfaces;

public interface IMapeamentoFonteRepository
{
    Task<MapeamentoFonte?> GetByIdAsync(Guid id, CancellationToken ct);
    /// <summary>Última versão de mapeamento desta fonte (0 se não houver).</summary>
    Task<int> UltimaVersaoAsync(Guid fonteDadosId, CancellationToken ct);
    Task<IReadOnlyList<MapeamentoFonte>> ListByFonteAsync(Guid fonteDadosId, CancellationToken ct);
    Task AddAsync(MapeamentoFonte mapeamento, CancellationToken ct);
}
