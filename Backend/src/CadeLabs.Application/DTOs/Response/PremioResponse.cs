namespace CadeLabs.Application.DTOs.Response;

public record PremioResponse(decimal Puro, decimal Margem, decimal Imposto, decimal Total, IReadOnlyList<string> Passos);
