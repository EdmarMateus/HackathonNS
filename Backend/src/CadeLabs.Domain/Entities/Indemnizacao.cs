using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

public class Indemnizacao : BaseEntity
{
    public Guid ApoliceId { get; set; }
    public decimal ValorCalculado { get; set; }
    public EstadoIndemnizacao Estado { get; set; }
    public string Explicacao { get; set; } = string.Empty;
    public DateTime CalculadaEm { get; set; } = DateTime.UtcNow;
}
