namespace CadeLabs.Application.DTOs.Request;

/// <summary>Área tal como a pessoa a escreveu. Unidade: "ha" (por omissão), "m2" ou "km2".</summary>
public record AreaRequest(decimal Valor, string? Unidade);
