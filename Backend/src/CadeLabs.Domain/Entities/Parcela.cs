using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

public class Parcela : BaseEntity
{
    public string Nome { get; set; } = string.Empty;
    public Cultura Cultura { get; set; }
    public decimal AreaHectares { get; set; }
    public Guid FazendaId { get; set; }
}
