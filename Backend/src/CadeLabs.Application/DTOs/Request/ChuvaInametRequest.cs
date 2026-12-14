namespace CadeLabs.Application.DTOs.Request;

/// <summary>
/// Leitura diária de chuva. Dois formatos aceites:
///   1. { estacaoId, data, milimetros } — estação (ou célula) já registada;
///   2. { fonteTipo: "ESTACAO" | "CHIRPS_GRADE", fonteId, data, milimetros } — fonteId é o código da estação
///      ou a célula da grelha ("CHIRPS:-14.925:13.475" ou "-14.925,13.475"); uma célula nova é criada.
/// Repetir a mesma fonte e data actualiza a leitura (não duplica nem volta a notificar).
/// </summary>
public record ChuvaInametRequest(Guid? EstacaoId, DateOnly Data, decimal Milimetros, string? FonteTipo = null, string? FonteId = null);
