using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

public record EventoSegurancaResponse(
    Guid Id,
    DateTime Em,
    TipoEventoSeguranca Tipo,
    Guid? UtilizadorId,
    string? EmailMascarado,
    string Actor,
    string? Ip,
    string? UserAgent,
    string? CorrelationId,
    string Detalhe);
