using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

public class ObservacaoChuva : BaseEntity
{
    public Guid EstacaoId { get; set; }
    public DateOnly Data { get; set; }
    public decimal Milimetros { get; set; }
    public OrigemDados Fonte { get; set; }
    public DateTime RecebidoEm { get; set; } = DateTime.UtcNow;
}
