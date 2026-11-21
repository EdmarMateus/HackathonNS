namespace CadeLabs.Domain.Entities;

public sealed class RegistoAuditoria
{
    private RegistoAuditoria() { }

    public Guid Id { get; internal set; }
    public Guid? UtilizadorId { get; internal set; }
    public string Accao { get; internal set; } = null!;
    public string TipoRecurso { get; internal set; } = null!;
    public Guid RecursoId { get; internal set; }
    public string? IdCorrelacao { get; internal set; }
    public string? DetalhesJson { get; internal set; }
    public DateTimeOffset OcorridoEm { get; internal set; }
}
