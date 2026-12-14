using CadeLabs.Domain.Entities.Common;

namespace CadeLabs.Domain.Entities;

/// <summary>
/// Climatologia por pêntada do ano, local e fonte, na janela da normal (ex.: 1991–2020), recalculada por trabalho.
/// Só entram pêntadas completas. PercentisJson: {"10": 0.0, "50": 12.3, ...} em mm.
/// </summary>
public class ClimatologiaPentada : BaseEntity
{
    public Guid LocalObservacaoId { get; set; }
    public Guid FonteDadosId { get; set; }
    public int PentadaDoAno { get; set; }
    public int AnoInicio { get; set; }
    public int AnoFim { get; set; }
    /// <summary>Anos da janela com a pêntada completa.</summary>
    public int AnosComDado { get; set; }
    public decimal? MediaMm { get; set; }
    public string PercentisJson { get; set; } = "{}";
    public string Metodo { get; set; } = string.Empty;
    public DateTime CalculadaEm { get; set; }
}
