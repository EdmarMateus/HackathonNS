using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

public class EstacaoMeteorologica : BaseEntity
{
    public string Nome { get; set; } = string.Empty;
    public Provincia Provincia { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    /// <summary>Metros acima do nível do mar; nulo se desconhecida.</summary>
    public double? Altitude { get; set; }
    public OrigemDados Fonte { get; set; } = OrigemDados.Inamet;
    /// <summary>Código externo (INAMET, ou "CHIRPS:-14.925:13.475" para uma célula da grelha). Único quando existe.</summary>
    public string? Codigo { get; set; }
    /// <summary>Estação ou célula da grelha de satélite. As leituras guardam-se da mesma forma (mm por dia).</summary>
    public TipoFonteChuva Tipo { get; set; } = TipoFonteChuva.Estacao;
    /// <summary>Estação de exemplo criada para a demo (nome com [DEMO]); não é uma estação real.</summary>
    public bool Demo { get; set; }
    /// <summary>Estação virtual (código com sufixo VS): série estimada, não medida. Calculado, não é coluna.</summary>
    public bool Virtual => Codigo?.EndsWith("-VS", StringComparison.OrdinalIgnoreCase) ?? false;
}
