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
    public string? AutorizadoPor { get; set; }
    public DateTime? AutorizadoEm { get; set; }
    public DateTime? PagoEm { get; set; }
}
