using CadeLabs.Domain.Entities.Common;

namespace CadeLabs.Domain.Entities;

public class Parcela : BaseEntity
{
    public string Nome { get; set; } = string.Empty;
    public string Cultura { get; set; } = string.Empty;
    public decimal AreaHectares { get; set; }
    public Guid FazendaId { get; set; }
}
