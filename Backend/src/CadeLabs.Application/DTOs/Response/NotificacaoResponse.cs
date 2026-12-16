using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

public record NotificacaoResponse(
    Guid Id,
    Guid AgricultorId,
    Guid? ApoliceId,
    TipoNotificacao Tipo,
    string TipoNome,
    string Titulo,
    string Mensagem,
    bool Lida,
    DateTime CriadaEm)
{
    /// <summary>Texto curto para a lista e as notificações do telefone: nunca mostra montantes (T7).</summary>
    public string PreVisualizacao { get; init; } = Notificacoes.PreVisualizacao.De(Titulo, Mensagem);
}
