using CadeLabs.Application.Subscricao;

namespace CadeLabs.Application.DTOs.Response;

/// <summary>Chuva do período de cobertura até hoje. Não é uma decisão: a seca só se decide no fim do período.</summary>
/// <param name="Estado">PorIniciar, EmCurso ou Terminado.</param>
/// <param name="Nivel">Nível já atingido (no fim do período; durante ele, só excesso).</param>
public record AcompanhamentoResponse(DateOnly Inicio, DateOnly Fim, string Estado, int DiasPeriodo, int DiasComDados, decimal AcumuladoMm, decimal NormalMm,
    decimal IndicePct, string? Nivel, IReadOnlyList<LimiteApolice> Limites, string Mensagem, IReadOnlyList<PontoSerieResponse> SerieDiaria);

/// <summary>Um dia do período: mm do dia (nulo = sem leitura) e acumulado até esse dia.</summary>
public record PontoSerieResponse(DateOnly Data, decimal? Mm, decimal AcumuladoMm);
