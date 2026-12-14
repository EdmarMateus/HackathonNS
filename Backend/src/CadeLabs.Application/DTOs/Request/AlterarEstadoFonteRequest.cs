using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Request;

/// <summary>Activa/desactiva uma fonte e/ou muda o estado e o papel (campos omitidos ficam como estão). O motivo fica na auditoria.</summary>
public record AlterarEstadoFonteRequest(bool? Activa, EstadoFonte? Estado, PapelFonte? Papel, string? Motivo);
