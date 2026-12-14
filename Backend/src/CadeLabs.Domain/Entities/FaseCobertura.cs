using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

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
    /// <summary>Índice desta fase. Registos antigos: chuva acumulada.</summary>
    public TipoIndice Indice { get; set; } = TipoIndice.AcumuladaMm;
    /// <summary>Limiar onde começa a pagar, na unidade do índice (mm para chuva acumulada: paga ABAIXO; dias para CDD: paga ACIMA).</summary>
    public decimal GatilhoMm { get; set; }
    /// <summary>Limiar onde paga o máximo da fase, na unidade do índice.</summary>
    public decimal SaidaMm { get; set; }
}
