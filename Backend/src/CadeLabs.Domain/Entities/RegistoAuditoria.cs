namespace CadeLabs.Domain.Entities;

public sealed class RegistoAuditoria
{
    private RegistoAuditoria() { }

    public static RegistoAuditoria Criar(Guid id, Guid? utilizadorId, string accao, string tipoRecurso,
        Guid recursoId, string? correlacao, string? detalhesJson, DateTimeOffset ocorridoEm) => new()
        {
            Id = id,
            UtilizadorId = utilizadorId,
            Accao = accao,
            TipoRecurso = tipoRecurso,
            RecursoId = recursoId,
            IdCorrelacao = correlacao,
            DetalhesJson = detalhesJson,
            OcorridoEm = ocorridoEm
        };

    public Guid Id { get; internal set; }
    public Guid? UtilizadorId { get; internal set; }
    public string Accao { get; internal set; } = null!;
    public string TipoRecurso { get; internal set; } = null!;
    public Guid RecursoId { get; internal set; }
    public string? IdCorrelacao { get; internal set; }
    public string? DetalhesJson { get; internal set; }
    public DateTimeOffset OcorridoEm { get; internal set; }
}
