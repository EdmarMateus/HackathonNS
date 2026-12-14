using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Models;

namespace CadeLabs.Application.Interfaces;

public interface IObservacaoService
{
    /// <summary>
    /// Guarda o ficheiro bruto (com hash) e ingere as observações do CSV observacao_v1.
    /// Tudo ou nada: se uma linha for inválida, nada é gravado e a resposta lista os erros por linha.
    /// </summary>
    Task<IngestaoObservacoesResponse> ImportarCsvAsync(string nomeFicheiro, byte[] conteudo, CancellationToken ct);

    /// <summary>
    /// Valida e grava observações no contrato observacao_v1. Idempotente por fonte + versão + local + período:
    /// repetir não duplica; o mesmo período com outro valor na mesma versão é recusado (CONFLITO_MESMA_VERSAO).
    /// Valor em falta fica EmFalta, nunca zero.
    /// </summary>
    Task<IngestaoObservacoesResponse> IngerirAsync(IReadOnlyList<ObservacaoV1> observacoes, string hashOrigem, CancellationToken ct);

    Task<IReadOnlyList<ObservacaoPrecipitacaoResponse>> ListAsync(Guid localId, DateOnly inicio, DateOnly fim, CancellationToken ct);
}
