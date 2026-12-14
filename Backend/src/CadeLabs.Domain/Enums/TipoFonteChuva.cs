using System.ComponentModel;

namespace CadeLabs.Domain.Enums;

/// <summary>De onde vem a chuva diária que decide o seguro. O motor trata as duas da mesma forma (mm por dia).</summary>
public enum TipoFonteChuva
{
    /// <summary>Estação meteorológica (INAMET) a menos do raio máximo do produto.</summary>
    [Description("Estação meteorológica")] Estacao = 1,
    /// <summary>Célula da grelha de satélite CHIRPS (0,05°, cerca de 5 km).</summary>
    [Description("Grelha de satélite CHIRPS")] ChirpsGrade = 2
}
