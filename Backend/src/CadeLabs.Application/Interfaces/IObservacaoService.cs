using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Models;

namespace CadeLabs.Application.Interfaces;

public interface IObservacaoService
{
    /// <summary>
    /// Lê uma fonte com o seu adaptador (FonteDados.TipoAdapter + ConfigJson) e ingere o resultado. Ficheiro opcional
    /// (adaptadores de ficheiro); local e período para adaptadores que vão buscar dados. Todas as observações têm de ser da fonte.
    /// </summary>
    Task<IngestaoObservacoesResponse> IngerirDaFonteAsync(Guid fonteId, Guid? localId, DateOnly? inicio, DateOnly? fim,
        string? nomeFicheiro, byte[]? conteudo, CancellationToken ct);

    /// <summary>
    /// Valida as regras e grava observações já normalizadas. Idempotente por fonte + versão + local + período:
    /// repetir não duplica; o mesmo período com outro valor na mesma versão é recusado (CONFLITO_MESMA_VERSAO).
    /// Valor em falta fica EmFalta, nunca zero. Locais novos são criados a partir do contrato, Por validar.
    /// Com <see cref="OpcoesIngestao.Seco"/> não grava nada e devolve o que gravaria.
    /// </summary>
    Task<IngestaoObservacoesResponse> IngerirAsync(IReadOnlyList<ObservacaoContrato> observacoes, string hashOrigem, CancellationToken ct,
        OpcoesIngestao? opcoesIngestao = null);

    Task<IReadOnlyList<ObservacaoPrecipitacaoResponse>> ListAsync(Guid localId, DateOnly inicio, DateOnly fim, CancellationToken ct);
}
