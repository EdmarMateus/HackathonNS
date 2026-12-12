using CadeLabs.Domain.Entities;

namespace CadeLabs.Domain.Interfaces;

public interface IObservacaoChuvaRepository
{
    Task<ObservacaoChuva?> GetAsync(Guid estacaoId, DateOnly data, CancellationToken ct);
    Task<IReadOnlyList<ObservacaoChuva>> ListAsync(Guid estacaoId, DateOnly de, DateOnly ate, CancellationToken ct);
    Task AddAsync(ObservacaoChuva observacao, CancellationToken ct);
    /// <summary>Apaga apenas leituras com Fonte = Simulada no intervalo.</summary>
    Task<int> DeleteSimuladasAsync(Guid estacaoId, DateOnly de, DateOnly ate, CancellationToken ct);
}
