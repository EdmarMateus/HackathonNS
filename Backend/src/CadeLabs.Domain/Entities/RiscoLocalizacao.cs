using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

/// <summary>
/// Resultado do risco de uma referência (Anexo A.2), guardado para não recalcular. Único por referência, cultura, período, versão dos
/// parâmetros e versão dos dados: mudar um parâmetro ou os dados dá uma linha nova.
/// </summary>
public class RiscoLocalizacao : BaseEntity
{
    /// <summary>Código da estação ou da célula ("INAMET-GABELA", "CHIRPS:-14.925:13.475").</summary>
    public string ReferenciaCodigo { get; set; } = string.Empty;
    public string ReferenciaNome { get; set; } = string.Empty;
    public TipoFonteChuva ReferenciaTipo { get; set; }
    public Provincia Provincia { get; set; }
    public Cultura Cultura { get; set; }
    /// <summary>"1101-0331".</summary>
    public string Periodo { get; set; } = string.Empty;
    public string VersaoParametros { get; set; } = string.Empty;
    public string VersaoDados { get; set; } = string.Empty;
    public EstadoLocalizacao Estado { get; set; }
    /// <summary>PE, σ e frequência em fracção; nulos sem dados que cheguem.</summary>
    public decimal? PerdaEsperada { get; set; }
    public decimal? DesvioPadrao { get; set; }
    public decimal? Frequencia { get; set; }
    public decimal? NormalMm { get; set; }
    public decimal? TaxaComercialPct { get; set; }
    public DateTime CalculadoEm { get; set; }
    /// <summary>O resultado completo (ResultadoRisco), com a série ano a ano.</summary>
    public string ResultadoJson { get; set; } = "{}";
}
