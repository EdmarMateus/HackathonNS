using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Interfaces;

public interface IParametroActuarialRepository
{
    /// <summary>Com tracking. O código não distingue maiúsculas.</summary>
    Task<ParametroActuarial?> GetByCodigoAsync(string codigo, CancellationToken ct);
    Task<IReadOnlyList<ParametroActuarial>> ListAsync(CancellationToken ct);
    Task AddAsync(ParametroActuarial parametro, CancellationToken ct);

    /// <summary>Versões gravadas de um parâmetro, da mais recente para a mais antiga.</summary>
    Task<IReadOnlyList<ParametroActuarialVersao>> ListVersoesAsync(string codigo, CancellationToken ct);
    Task<ParametroActuarialVersao?> GetVersaoAsync(string codigo, int versao, CancellationToken ct);
    Task AddVersaoAsync(ParametroActuarialVersao versao, CancellationToken ct);

    Task<IReadOnlyList<LigacaoParametro>> ListLigacoesAsync(TipoEntidadeParametro tipo, Guid entidadeId, CancellationToken ct);
    Task AddLigacaoAsync(LigacaoParametro ligacao, CancellationToken ct);
}
