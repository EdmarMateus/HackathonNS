namespace CadeLabs.Application.Demo;

/// <summary>Chuva diária (mm) da fonte simulada. Cada lista tem 30 dias.</summary>
public static class RoteirosChuva
{
    /// <summary>Primeiros 30 dias: 74 mm.</summary>
    public static readonly IReadOnlyList<decimal> Fase1 =
        [0, 0, 5, 12, 0, 0, 3, 0, 8, 0, 0, 6, 0, 0, 10, 0, 0, 4, 0, 0, 7, 0, 0, 9, 0, 0, 0, 6, 0, 4];

    /// <summary>Dias seguintes, roteiro seco: 44 mm.</summary>
    public static readonly IReadOnlyList<decimal> Fase2CenarioA =
        [0, 0, 0, 3, 0, 0, 0, 0, 6, 0, 0, 0, 2, 0, 0, 0, 9, 0, 0, 0, 0, 4, 0, 0, 0, 12, 0, 0, 8, 0];

    /// <summary>Dias seguintes, roteiro normal: 112 mm.</summary>
    public static readonly IReadOnlyList<decimal> Fase2CenarioB =
        [6, 0, 9, 0, 4, 12, 0, 0, 7, 3, 0, 10, 0, 5, 0, 8, 0, 0, 11, 2, 0, 6, 9, 0, 4, 0, 7, 0, 5, 4];
}
