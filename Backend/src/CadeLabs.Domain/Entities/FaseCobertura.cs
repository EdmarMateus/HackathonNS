using CadeLabs.Domain.Entities.Common;

namespace CadeLabs.Domain.Entities;

public class FaseCobertura : BaseEntity
{
    public Guid ProdutoId { get; set; }
    public string Nome { get; set; } = string.Empty;
    /// <summary>Dia relativo à sementeira (0 = dia da sementeira).</summary>
    public int DiaInicio { get; set; }
    public int DiaFim { get; set; }
    /// <summary>Fracção do capital atribuída a esta fase (0,40 = 40%).</summary>
    public decimal PesoCapital { get; set; }
    /// <summary>Abaixo deste acumulado começa a pagar.</summary>
    public decimal GatilhoMm { get; set; }
    /// <summary>Igual ou abaixo deste acumulado paga o máximo da fase.</summary>
    public decimal SaidaMm { get; set; }
}
