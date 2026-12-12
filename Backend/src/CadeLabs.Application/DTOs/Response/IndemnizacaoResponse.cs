using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

public record IndemnizacaoResponse(
    Guid Id,
    decimal ValorCalculado,
    EstadoIndemnizacao Estado,
    string EstadoNome,
    string Explicacao,
    DateTime CalculadaEm,
    string? AutorizadoPor,
    DateTime? AutorizadoEm,
    DateTime? PagoEm);
