namespace CadeLabs.Application.DTOs.Request;

/// <summary>
/// Leitura diária de chuva. Dois formatos aceites:
///   1. { estacaoId, data, milimetros } — estação (ou célula) já registada;
///   2. { fonteTipo: "ESTACAO" | "CHIRPS_GRADE", fonteId, data, milimetros } — fonteId é o código da estação
///      ou a célula da grelha ("CHIRPS:-14.925:13.475" ou "-14.925,13.475"); uma célula nova é criada.
/// Repetir a mesma fonte e data actualiza a leitura (não duplica nem volta a notificar).
/// </summary>
/// <param name="IdExterno">Opcional (fecho dos dados, D8): identificador da leitura no INAMET. Repetir o mesmo id com o mesmo valor
/// devolve a leitura já gravada (Duplicado); com outro valor dá 409 ID_EXTERNO_CONFLITO.</param>
/// <param name="ObservadoEm">Opcional: quando foi medida (UTC). Serve para a frescura (atraso até à recepção).</param>
/// <param name="TemperaturaMinimaC">Opcional: guardada e consultável, não entra no cálculo.</param>
public record ChuvaInametRequest(Guid? EstacaoId, DateOnly Data, decimal Milimetros, string? FonteTipo = null, string? FonteId = null,
    string? IdExterno = null, DateTime? ObservadoEm = null, decimal? TemperaturaMinimaC = null, decimal? TemperaturaMaximaC = null);
