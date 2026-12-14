using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Models;

namespace CadeLabs.Application.Interfaces;

public interface IObservacaoService
{
    /// <summary>
    /// Guarda o ficheiro bruto (com hash), lê-o com o adaptador de importação (Observacoes:AdaptadorImportacao),
    /// valida cada observação contra o esquema do contrato e ingere-as. Tudo ou nada: erros por linha.
    /// </summary>
    Task<IngestaoObservacoesResponse> ImportarAsync(string nomeFicheiro, byte[] conteudo, CancellationToken ct);

    /// <summary>
    /// Lê uma fonte com o seu adaptador (FonteDados.TipoAdapter + ConfigJson) e ingere o resultado. Ficheiro opcional
    /// (adaptadores de ficheiro); local e período para adaptadores que vão buscar dados. Todas as observações têm de ser da fonte.
    /// </summary>
    Task<IngestaoObservacoesResponse> IngerirDaFonteAsync(Guid fonteId, Guid? localId, DateOnly? inicio, DateOnly? fim,
        string? nomeFicheiro, byte[]? conteudo, CancellationToken ct);

    /// <summary>
    /// Valida as regras e grava observações já normalizadas. Idempotente por fonte + versão + local + período:
    /// repetir não duplica; o mesmo período com outro valor na mesma versão é recusado (CONFLITO_MESMA_VERSAO).
    /// Valor em falta fica EmFalta, nunca zero. Locais novos são criados a partir do contrato.
    /// </summary>
    Task<IngestaoObservacoesResponse> IngerirAsync(IReadOnlyList<ObservacaoContrato> observacoes, string hashOrigem, CancellationToken ct);

    Task<IReadOnlyList<ObservacaoPrecipitacaoResponse>> ListAsync(Guid localId, DateOnly inicio, DateOnly fim, CancellationToken ct);
}
