using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

/// <summary>Registo imutável de uma acção relevante (quem, o quê, sobre que entidade).</summary>
public class RegistoAuditoria : BaseEntity
{
    public DateTime Em { get; set; } = DateTime.UtcNow;
    public PerfilActor Perfil { get; set; } = PerfilActor.Sistema;
    public string Actor { get; set; } = string.Empty;
    public string Accao { get; set; } = string.Empty;
    public string Entidade { get; set; } = string.Empty;
    public Guid? EntidadeId { get; set; }
    public string Detalhe { get; set; } = string.Empty;
}
