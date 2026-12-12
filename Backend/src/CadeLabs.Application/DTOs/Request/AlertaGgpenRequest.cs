using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Request;

/// <summary>Alerta de seca do GGPEN para uma província. Só avisa; não entra no cálculo.</summary>
public record AlertaGgpenRequest(Provincia Provincia, string Descricao, DateOnly Data);
