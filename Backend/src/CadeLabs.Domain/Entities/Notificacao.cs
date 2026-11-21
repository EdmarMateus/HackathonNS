using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

public sealed class Notificacao
{
    private Notificacao() { }

    public Guid Id { get; internal set; }
    public Guid AgricultorId { get; internal set; }
    public string Canal { get; internal set; } = null!;
    public string Assunto { get; internal set; } = null!;
    public string Conteudo { get; internal set; } = null!;
    public EstadoNotificacaoEnum Estado { get; internal set; }
    public DateTimeOffset CriadaEm { get; internal set; }
    public DateTimeOffset? EnviadaEm { get; internal set; }
    public DateTimeOffset? LidaEm { get; internal set; }
}
