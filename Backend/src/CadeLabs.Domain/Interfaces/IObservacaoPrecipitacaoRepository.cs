using CadeLabs.Domain.Entities;

namespace CadeLabs.Domain.Interfaces;

public interface IObservacaoPrecipitacaoRepository
{
    /// <summary>A observação com esta chave de idempotência, se existir.</summary>
    Task<ObservacaoPrecipitacao?> GetAsync(Guid versaoId, Guid localId, DateOnly inicio, DateOnly fim, CancellationToken ct);
    /// <summary>Observações do local cujo período cruza [inicio, fim], por data.</summary>
    Task<IReadOnlyList<ObservacaoPrecipitacao>> ListAsync(Guid localId, DateOnly inicio, DateOnly fim, CancellationToken ct);
    /// <summary>Observações destas fontes nestes locais cujo período cruza [inicio, fim].</summary>
    Task<IReadOnlyList<ObservacaoPrecipitacao>> ListAsync(IReadOnlyCollection<Guid> fonteIds, IReadOnlyCollection<Guid> localIds,
        DateOnly inicio, DateOnly fim, CancellationToken ct);
    Task AddAsync(ObservacaoPrecipitacao observacao, CancellationToken ct);
    Task<int> CountByLoteAsync(Guid loteImportacaoId, CancellationToken ct);
    /// <summary>Apaga as observações deste lote (e só essas). Devolve quantas apagou.</summary>
    Task<int> RemoveByLoteAsync(Guid loteImportacaoId, CancellationToken ct);
    /// <summary>
    /// Marca com esta qualidade as observações diárias deste lote, nestes dias, cujo valor é zero (nunca as em falta nem as com chuva).
    /// O valor não muda. Devolve quantas marcou.
    /// </summary>
    Task<int> MarcarZerosAsync(Guid loteImportacaoId, IReadOnlyCollection<DateOnly> dias, Enums.QualidadeObservacao qualidade, CancellationToken ct);
}
