using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

/// <param name="Frescura">"Fresca", "Atrasada" (passou FRESCURA_DEGRADADA_DIAS) ou "SemDados".</param>
/// <param name="EstadoCalibracao">"NuncaCalibrada", "Actualizada" ou "Desactualizada" (entraram dados depois da última calibração).</param>
public record EstadoFonteDadosResponse(Guid FonteDadosId, string Codigo, string Nome, PapelFonte Papel, string PapelNome, EstadoFonte Estado, bool Activa,
    DateTime? UltimaIngestao, int? DiasSemDados, string Frescura, SaudeDados Saude, string SaudeNome, decimal CompletudePct, int LocaisComDados,
    string EstadoCalibracao, IReadOnlyList<string> Motivos);

/// <param name="Pipeline">Os passos por que passa cada entrada, por ordem (todos em trabalhos: GET /trabalhos/{id}).</param>
public record DadosEstadoResponse(DateTime GeradoEm, IReadOnlyList<string> Pipeline, IReadOnlyDictionary<string, int> ObservacoesPorEstado,
    int ConflitosPendentes, DateTime? UltimaCalibracao, IReadOnlyList<EstadoFonteDadosResponse> Fontes)
{
    // A11 (ecrã N08): campos novos.
    /// <summary>Fontes activas n de m e as atrasadas com o atraso em horas desde a última ingestão.</summary>
    public FontesActivasResponse? FontesActivas { get; init; }
    /// <summary>Observações diárias em falta ou rejeitadas nos últimos JanelaQualidadeDias dias (locais com província).</summary>
    public int? PeriodosEmFalta { get; init; }
    /// <summary>Completude média (% de dias com valor válido) nos últimos JanelaQualidadeDias dias.</summary>
    public decimal? QualidadeMediaPct { get; init; }
    public IReadOnlyList<QualidadeProvinciaResponse>? QualidadePorProvincia { get; init; }
    public decimal? LimiarQualidadeMinimoPct { get; init; }
    public int? JanelaQualidadeDias { get; init; }
}
