using System.ComponentModel;

namespace CadeLabs.Domain.Enums;

/// <summary>De onde vem a água da parcela, segundo o agricultor. É informativo.</summary>
public enum TipoFonteAgua
{
    [Description("Só chuva")] SoChuva = 1,
    [Description("Rio")] Rio = 2,
    [Description("Lago ou lagoa")] Lago = 3,
    [Description("Poço ou cacimba")] Poco = 4,
    [Description("Furo")] Furo = 5,
    [Description("Charca")] Charca = 6
}
