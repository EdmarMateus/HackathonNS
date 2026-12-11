using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

public class AvaliacaoFase : BaseEntity
{
    public Guid ApoliceId { get; set; }
    public Guid FaseId { get; set; }
    public decimal AcumuladoMm { get; set; }
    public int DiasComDados { get; set; }
    public int DiasJanela { get; set; }
    public EstadoAvaliacaoFase Estado { get; set; } = EstadoAvaliacaoFase.EmObservacao;
    /// <summary>0 = sem perda, 1 = perda máxima da fase.</summary>
    public decimal Severidade { get; set; }
    public decimal ValorCalculado { get; set; }
    public string Explicacao { get; set; } = string.Empty;
    public string PassosJson { get; set; } = "[]";
}
