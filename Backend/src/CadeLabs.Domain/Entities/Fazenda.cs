using CadeLabs.Domain.Entities.Common;

namespace CadeLabs.Domain.Entities;

public class Fazenda : BaseEntity
{
    public string Nome { get; set; } = string.Empty;
    public string Provincia { get; set; } = string.Empty;
    public string Municipio { get; set; } = string.Empty;
    public string? Localizacao { get; set; }
    public decimal AreaHectares { get; set; }
    public Guid AgricultorId { get; set; }
}
