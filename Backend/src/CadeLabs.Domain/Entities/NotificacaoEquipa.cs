using CadeLabs.Domain.Entities.Common;

namespace CadeLabs.Domain.Entities;

/// <summary>
/// Aviso para quem trabalha na NOSSA. Sem InspectorId é da equipa (Gestor e Operador), partilhado: quando alguém o marca como lido, fica lido
/// para todos. Com InspectorId é só desse Inspector.
/// </summary>
public class NotificacaoEquipa : BaseEntity
{
    public string Titulo { get; set; } = string.Empty;
    public string Mensagem { get; set; } = string.Empty;
    /// <summary>Proposta a que o aviso diz respeito (para abrir o ecrã certo).</summary>
    public Guid? PropostaId { get; set; }
    /// <summary>Missão a que o aviso diz respeito.</summary>
    public Guid? MissaoId { get; set; }
    public Guid? InspectorId { get; set; }
    public bool Lida { get; set; }
    public DateTime CriadaEm { get; set; }
    public string? LidaPor { get; set; }
}
