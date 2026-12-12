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
    DateTime CriadaEm);
