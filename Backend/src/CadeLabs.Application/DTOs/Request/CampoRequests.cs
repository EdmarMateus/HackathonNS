namespace CadeLabs.Application.DTOs.Request;

/// <summary>B1: o Inspector propõe a data da visita (UTC, no futuro) ao agricultor.</summary>
public record ProporVisitaRequest(DateTime? Data, string? Motivo);

/// <summary>B1: o agricultor aceita (Confirmada), propõe outra data (Reagendada) ou recusa (motivo obrigatório).</summary>
public record ResponderVisitaRequest(bool? Aceitar, DateTime? NovaData, string? Motivo);

/// <summary>B2: preparação da visita (lista de verificação e notas).</summary>
public record PreparacaoVisitaRequest(IReadOnlyList<string>? Checklist, string? Notas);

/// <summary>B2: check-in no campo com a posição do telemóvel.</summary>
public record CheckInRequest(double? Latitude, double? Longitude, double? PrecisaoM);

/// <summary>B4: rascunho do relatório (todos opcionais ao guardar; obrigatórios ao enviar: causa, extensão e observações).</summary>
public record RelatorioMissaoV2Request(string? FaseCultura, decimal? ExtensaoDanosPct, string? CausaProvavel, string? Observacoes,
    string? Recomendacao);

/// <summary>B4: revisão do relatório enviado: Aprovar ou PedirComplemento (texto obrigatório neste caso).</summary>
public record RevisaoRelatorioRequest(string? Decisao, string? Texto);
