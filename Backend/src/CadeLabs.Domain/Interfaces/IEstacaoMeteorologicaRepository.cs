using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Interfaces;

public interface IEstacaoMeteorologicaRepository
{
    Task<EstacaoMeteorologica?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<EstacaoMeteorologica?> GetByNomeAsync(string nome, CancellationToken ct);
    Task<IReadOnlyList<EstacaoMeteorologica>> ListAsync(CancellationToken ct);
    Task<IReadOnlyList<EstacaoMeteorologica>> ListByProvinciaAsync(Provincia provincia, CancellationToken ct);
    Task<EstacaoMeteorologica?> GetByCodigoAsync(string codigo, CancellationToken ct);
    /// <summary>Só estações (sem células da grelha), para procurar a mais próxima.</summary>
    Task<IReadOnlyList<EstacaoMeteorologica>> ListEstacoesAsync(CancellationToken ct);
    /// <summary>Com tracking, para alterar (importação).</summary>
    Task<EstacaoMeteorologica?> GetForUpdateByCodigoAsync(string codigo, CancellationToken ct);
    Task AddAsync(EstacaoMeteorologica estacao, CancellationToken ct);
}
