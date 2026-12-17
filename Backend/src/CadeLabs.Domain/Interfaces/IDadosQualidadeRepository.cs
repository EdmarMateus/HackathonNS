using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Interfaces;

/// <summary>Resumo das observações de um par fonte × local numa janela (saúde dos dados, fecho D3).</summary>
public record ResumoSerieObservacoes(Guid FonteDadosId, Guid LocalObservacaoId, int ComValor, int Suspeitas, int Rejeitadas,
    DateOnly? UltimaData, DateTime? UltimaIngestao);

/// <summary>Persistência do fecho dos dados: conflitos em quarentena, NDVI, áreas agrícolas, temperatura e consultas de qualidade.</summary>
public interface IDadosQualidadeRepository
{
    Task AddConflitoAsync(ConflitoObservacao conflito, CancellationToken ct);
    Task<bool> ExisteConflitoAsync(Guid observacaoId, string hashOrigemNovo, CancellationToken ct);
    Task<ConflitoObservacao?> GetConflitoAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<ConflitoObservacao>> ListConflitosAsync(EstadoConflitoObservacao? estado, int limite, CancellationToken ct);
    Task<int> ContarConflitosAsync(EstadoConflitoObservacao estado, CancellationToken ct);

    /// <summary>Observações de um par (ou de uma fonte toda) num período, para as regras de qualidade. Ordenadas por local e data.</summary>
    Task<IReadOnlyList<ObservacaoPrecipitacao>> ObservacoesParaQualidadeAsync(Guid? fonteId, Guid? localId, DateOnly? desde, CancellationToken ct);

    /// <summary>
    /// Grava de uma vez o estado e o motivo de qualidade das observações alteradas (F4). No PostgreSQL: COPY para uma tabela
    /// temporária e um só UPDATE, e as entidades deixam de estar por gravar. Noutras bases o SaveChanges trata delas.
    /// </summary>
    Task GravarQualidadeAsync(IReadOnlyList<ObservacaoPrecipitacao> alteradas, CancellationToken ct) => Task.CompletedTask;

    /// <summary>
    /// As mesmas observações, só para ler ou para gravar com <see cref="GravarQualidadeAsync"/> (F4): sem o EF as acompanhar,
    /// que com milhares de linhas custava segundos em cada SaveChanges.
    /// </summary>
    Task<IReadOnlyList<ObservacaoPrecipitacao>> ObservacoesParaQualidadeLeituraAsync(Guid? fonteId, Guid? localId, DateOnly? desde, CancellationToken ct) =>
        ObservacoesParaQualidadeAsync(fonteId, localId, desde, ct);
    Task<ObservacaoPrecipitacao?> GetObservacaoAsync(Guid id, CancellationToken ct);
    /// <summary>Contagens por par fonte × local a partir de <paramref name="desde"/> (completude, frescura).</summary>
    Task<IReadOnlyList<ResumoSerieObservacoes>> ResumoSeriesAsync(DateOnly desde, CancellationToken ct);
    /// <summary>Totais por estado de qualidade (toda a base).</summary>
    Task<IReadOnlyDictionary<EstadoQualidadeObservacao, int>> TotaisPorEstadoAsync(CancellationToken ct);
    /// <summary>Observações marcadas como simuladas num período e local (nunca decidem pagamentos).</summary>
    Task<int> ContarSimuladasAsync(Guid localId, IReadOnlyCollection<Guid> fonteIds, DateOnly inicio, DateOnly fim, CancellationToken ct);
    /// <summary>Última ingestão de cada fonte (para a frescura e a calibração desactualizada).</summary>
    Task<IReadOnlyDictionary<Guid, DateTime>> UltimaIngestaoPorFonteAsync(CancellationToken ct);
    /// <summary>Quando acabou o último trabalho concluído deste tipo (para dizer se a calibração está desactualizada).</summary>
    Task<DateTime?> UltimoTrabalhoConcluidoAsync(Enums.TipoTrabalho tipo, CancellationToken ct);

    Task<IndiceVegetacao?> GetIndiceAsync(string idExterno, CancellationToken ct);
    Task AddIndiceAsync(IndiceVegetacao indice, CancellationToken ct);
    Task<IReadOnlyList<IndiceVegetacao>> ListIndicesAsync(Guid? parcelaId, Provincia? provincia, DateOnly? desde, DateOnly? ate, CancellationToken ct);
    Task<AreaAgricola?> GetAreaAsync(string idExterno, CancellationToken ct);
    Task AddAreaAsync(AreaAgricola area, CancellationToken ct);
    Task<IReadOnlyList<AreaAgricola>> ListAreasAsync(Provincia? provincia, CancellationToken ct);
    Task<TemperaturaObservada?> GetTemperaturaAsync(Guid estacaoId, DateOnly data, CancellationToken ct);
    Task AddTemperaturaAsync(TemperaturaObservada t, CancellationToken ct);
    Task<IReadOnlyList<TemperaturaObservada>> ListTemperaturasAsync(Guid estacaoId, DateOnly desde, DateOnly ate, CancellationToken ct);
}
