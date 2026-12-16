using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Request;

/// <summary>Validar, suspender ou fundir uma estação, sempre com motivo. FundirComId só no estado Fundida.</summary>
public record MudarEstadoEstacaoRequest(EstadoLocalObservacao Estado, string Motivo, Guid? FundirComId = null);
