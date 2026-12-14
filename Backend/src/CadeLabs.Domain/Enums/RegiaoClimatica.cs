using System.ComponentModel;

namespace CadeLabs.Domain.Enums;

/// <summary>
/// Regiões de chuva R1 a R7 do INAMET (o valor numérico é o número da região).
/// As épocas chuvosas de cada uma estão em <see cref="Catalogos.CatalogoRegioes"/>.
/// </summary>
public enum RegiaoClimatica
{
    [Description("R1 · Noroeste")] Noroeste = 1,
    [Description("R2 · Nordeste")] Nordeste = 2,
    [Description("R3 · Centro-Oeste")] CentroOeste = 3,
    [Description("R4 · Centro-Leste")] CentroLeste = 4,
    [Description("R5 · Sudoeste")] Sudoeste = 5,
    [Description("R6 · Centro-Sul")] CentroSul = 6,
    [Description("R7 · Sudeste")] Sudeste = 7
}
