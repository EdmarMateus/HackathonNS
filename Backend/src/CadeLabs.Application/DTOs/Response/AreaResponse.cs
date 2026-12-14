namespace CadeLabs.Application.DTOs.Response;

/// <summary>Área na unidade em que foi introduzida (só para mostrar). Texto: "2,5 km² = 250 ha".</summary>
public record AreaResponse(decimal Valor, string Unidade, string Sigla, decimal Hectares, string Texto);
