using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

/// <param name="Frescura">"Fresca", "Atrasada" (passou FRESCURA_DEGRADADA_DIAS) ou "SemDados".</param>
/// <param name="EstadoCalibracao">"NuncaCalibrada", "Actualizada" ou "Desactualizada" (entraram dados depois da última calibração).</param>
public record EstadoFonteDadosResponse(Guid FonteDadosId, string Codigo, string Nome, PapelFonte Papel, string PapelNome, EstadoFonte Estado, bool Activa,
    DateTime? UltimaIngestao, int? DiasSemDados, string Frescura, SaudeDados Saude, string SaudeNome, decimal CompletudePct, int LocaisComDados,
    string EstadoCalibracao, IReadOnlyList<string> Motivos);

/// <param name="Pipeline">Os passos por que passa cada entrada, por ordem (todos em trabalhos: GET /trabalhos/{id}).</param>
public record DadosEstadoResponse(DateTime GeradoEm, IReadOnlyList<string> Pipeline, IReadOnlyDictionary<string, int> ObservacoesPorEstado,
    int ConflitosPendentes, DateTime? UltimaCalibracao, IReadOnlyList<EstadoFonteDadosResponse> Fontes);
