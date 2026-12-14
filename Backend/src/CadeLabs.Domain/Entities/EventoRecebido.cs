using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

public class EventoRecebido : BaseEntity
{
    public OrigemDados Fonte { get; set; }
    public TipoEvento Tipo { get; set; }
    public Provincia? Provincia { get; set; }
    public string Descricao { get; set; } = string.Empty;
    public string PayloadJson { get; set; } = "{}";
    public DateTime RecebidoEm { get; set; } = DateTime.UtcNow;
}
