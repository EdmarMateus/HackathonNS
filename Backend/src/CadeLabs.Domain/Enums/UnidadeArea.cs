using System.ComponentModel;

namespace CadeLabs.Domain.Enums;

/// <summary>Unidade em que o agricultor introduziu a área. O domínio guarda sempre hectares.</summary>
public enum UnidadeArea
{
    [Description("ha")] Ha = 1,
    [Description("m²")] M2 = 2,
    [Description("km²")] Km2 = 3
}
