using CadeLabs.Domain.Entities;

namespace CadeLabs.Domain.Interfaces;

public interface IObservacaoPrecipitacaoRepository
{
    /// <summary>A observação com esta chave de idempotência, se existir.</summary>
    Task<ObservacaoPrecipitacao?> GetAsync(Guid versaoId, Guid localId, DateOnly inicio, DateOnly fim, CancellationToken ct);
    /// <summary>Observações do local cujo período cruza [inicio, fim], por data.</summary>
    Task<IReadOnlyList<ObservacaoPrecipitacao>> ListAsync(Guid localId, DateOnly inicio, DateOnly fim, CancellationToken ct);
    Task AddAsync(ObservacaoPrecipitacao observacao, CancellationToken ct);
}
