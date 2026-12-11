using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

public class Apolice : BaseEntity
{
    public string Numero { get; set; } = string.Empty;
    public Guid ParcelaId { get; set; }
    /// <summary>Nulo quando a apólice é recusada por não haver produto.</summary>
    public Guid? ProdutoId { get; set; }
    /// <summary>Nulo quando a apólice é recusada por não haver estação.</summary>
    public Guid? EstacaoId { get; set; }
    public decimal Capital { get; set; }
    public DateOnly DataSementeira { get; set; }
    public EstadoApolice Estado { get; set; }
    public string? MotivoRecusa { get; set; }
    public decimal PremioPuro { get; set; }
    public decimal Margem { get; set; }
    public decimal Imposto { get; set; }
    public decimal PremioTotal { get; set; }
    public DateTime DataAdesao { get; set; } = DateTime.UtcNow;
    public DateTime? DataActivacao { get; set; }
}
