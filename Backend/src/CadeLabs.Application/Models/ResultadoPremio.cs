namespace CadeLabs.Application.Models;

public record ResultadoPremio(
    decimal Puro,
    decimal Margem,
    decimal Imposto,
    decimal Total,
    IReadOnlyList<string> Passos);
