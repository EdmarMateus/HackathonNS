using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

public class ProdutoSeguro : BaseEntity
{
    public string Nome { get; set; } = string.Empty;
    public Cultura Cultura { get; set; }
    /// <summary>Fracção do capital (0,042 = 4,2%).</summary>
    public decimal TaxaPremio { get; set; }
    /// <summary>Fracção sobre o prémio puro (0,28 = 28%).</summary>
    public decimal MargemPercentual { get; set; }
    /// <summary>Fracção sobre prémio puro + margem (0,03 = 3%).</summary>
    public decimal ImpostoPercentual { get; set; }
    public decimal CapitalPorHectare { get; set; }
    public int PrazoAdesaoDiasAposSementeira { get; set; }
    public bool Activo { get; set; } = true;
    public List<FaseCobertura> Fases { get; set; } = [];
}
