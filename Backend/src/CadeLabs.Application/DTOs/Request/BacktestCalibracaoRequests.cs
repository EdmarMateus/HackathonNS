using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Request;

/// <param name="MesInicio">Mês do início da janela (1–12); DiaInicio no início de uma pêntada (1, 6, 11, 16, 21 ou 26).</param>
/// <param name="DuracaoDias">Múltiplo de 5 (pêntadas), até 180.</param>
public record BacktestRequest(Guid LocalObservacaoId, Guid FonteDadosId, int AnoInicio, int AnoFim, int MesInicio, int DiaInicio, int DuracaoDias);

/// <param name="ReferenciaFonteDadosId">A fonte de referência (o INAMET, no modelo da NOSSA).</param>
/// <param name="FonteDadosIds">Fontes a calibrar; por omissão, todas as activas excepto a referência.</param>
/// <param name="Regioes">Por omissão, todas.</param>
public record CalibracaoRequest(Guid ReferenciaFonteDadosId, IReadOnlyList<Guid>? FonteDadosIds, IReadOnlyList<RegiaoClimatica>? Regioes,
    DateOnly Inicio, DateOnly Fim);

public record ProporParametrosRequest(string? Motivo);
