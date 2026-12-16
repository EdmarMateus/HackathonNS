using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Interfaces;

/// <summary>
/// Resumo da série diária de uma estação (todas as fontes e versões): primeiro e último dia, dias distintos com valor
/// (sem Suspeito nem EmFalta), número de observações e quantas são Suspeito.
/// </summary>
public record SerieEstacao(Guid LocalId, DateOnly Primeira, DateOnly Ultima, int DiasComValor, int Observacoes, int Suspeitos);

/// <summary>Leituras agregadas para a cobertura por zona (uma consulta por tipo, nunca observação a observação).</summary>
public interface IConsultasCobertura
{
    Task<IReadOnlyList<ZonaGeografica>> ZonasAsync(CancellationToken ct);
    /// <summary>Série diária de cada estação (LocalObservacao do tipo Estação) com observações.</summary>
    Task<IReadOnlyList<SerieEstacao>> SeriesEstacoesAsync(CancellationToken ct);
    /// <summary>Regiões com uma fonte que tem calibração Homologada e margem de erro Homologada (as duas).</summary>
    Task<IReadOnlySet<RegiaoClimatica>> RegioesCalibradasAsync(CancellationToken ct);
}
