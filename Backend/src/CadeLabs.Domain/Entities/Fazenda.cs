using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.ValueObjects;

namespace CadeLabs.Domain.Entities;

public class Fazenda : BaseEntity
{
    public string Nome { get; set; } = string.Empty;
    public Localizacao Localizacao { get; set; } = new();
    public decimal AreaHectares { get; set; }
    public Guid AgricultorId { get; set; }
}
