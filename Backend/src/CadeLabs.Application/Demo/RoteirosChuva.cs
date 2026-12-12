namespace CadeLabs.Application.Demo;

/// <summary>Chuva diária (mm) dos cenários de demonstração. Cada lista tem 30 dias.</summary>
public static class RoteirosChuva
{
    /// <summary>Fase 1 (dias 0–29), igual em A e B: soma 74 mm (gatilho 60 → sem perda).</summary>
    public static readonly IReadOnlyList<decimal> Fase1 =
        [0, 0, 5, 12, 0, 0, 3, 0, 8, 0, 0, 6, 0, 0, 10, 0, 0, 4, 0, 0, 7, 0, 0, 9, 0, 0, 0, 6, 0, 4];

    /// <summary>Fase 2 do cenário A (seca): soma 44 mm → (90−44)/(90−30) × 300 000 = 230 000 AOA.</summary>
    public static readonly IReadOnlyList<decimal> Fase2CenarioA =
        [0, 0, 0, 3, 0, 0, 0, 0, 6, 0, 0, 0, 2, 0, 0, 0, 9, 0, 0, 0, 0, 4, 0, 0, 0, 12, 0, 0, 8, 0];

    /// <summary>Fase 2 do cenário B (chuva normal): soma 118 mm ≥ 90 → sem indemnização.</summary>
    public static readonly IReadOnlyList<decimal> Fase2CenarioB =
        [6, 0, 9, 0, 4, 12, 0, 0, 7, 3, 0, 10, 0, 5, 0, 8, 0, 0, 11, 2, 0, 6, 9, 0, 4, 0, 13, 0, 5, 4];
}
