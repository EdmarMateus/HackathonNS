using CadeLabs.Domain.Entities;

namespace CadeLabs.Domain.Interfaces;

public interface IObservacaoChuvaRepository
{
    Task<ObservacaoChuva?> GetAsync(Guid estacaoId, DateOnly data, CancellationToken ct);
    /// <summary>Valores à espera de confirmação do INAMET (A.7).</summary>
    Task<IReadOnlyList<ObservacaoChuva>> ListQuarentenaAsync(Guid? estacaoId, CancellationToken ct);
    Task<ObservacaoChuva?> GetByIdAsync(Guid id, CancellationToken ct);
    void Remove(ObservacaoChuva observacao);
    /// <summary>Leituras do intervalo, sem as que estão em quarentena.</summary>
    Task<IReadOnlyList<ObservacaoChuva>> ListAsync(Guid estacaoId, DateOnly de, DateOnly ate, CancellationToken ct);
    Task AddAsync(ObservacaoChuva observacao, CancellationToken ct);
    /// <summary>Leitura pelo identificador externo da fonte (fecho dos dados, D8).</summary>
    Task<ObservacaoChuva?> GetByIdExternoAsync(Enums.OrigemDados fonte, string idExterno, CancellationToken ct);
    /// <summary>Apaga apenas leituras com Fonte = Simulada no intervalo.</summary>
    Task<int> DeleteSimuladasAsync(Guid estacaoId, DateOnly de, DateOnly ate, CancellationToken ct);
}
