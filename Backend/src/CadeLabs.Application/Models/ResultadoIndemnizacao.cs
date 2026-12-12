namespace CadeLabs.Application.Models;

/// <param name="Decidida">true quando todas as fases estão Fechadas.</param>
/// <param name="Total">Soma das fases fechadas, limitada ao capital.</param>
public record ResultadoIndemnizacao(
    IReadOnlyList<ResultadoFase> Fases,
    bool Decidida,
    decimal Total,
    IReadOnlyList<string> Passos);
