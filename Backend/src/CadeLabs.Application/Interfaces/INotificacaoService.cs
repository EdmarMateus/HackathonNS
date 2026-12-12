using CadeLabs.Application.DTOs.Response;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Interfaces;

public interface INotificacaoService
{
    Task<IReadOnlyList<NotificacaoResponse>> ListAsync(Guid agricultorId, DateTime? desde, CancellationToken ct);
    /// <summary>Notificação directa ao agricultor, sem deduplicação (mensagens e decisões de casos).</summary>
    Task NotificarAgricultorAsync(Guid agricultorId, Guid? apoliceId, TipoNotificacao tipo, string titulo, string mensagem, CancellationToken ct);

    Task<NotificacaoResponse> MarcarLidaAsync(Guid id, CancellationToken ct);

    /// <summary>Cria (sem gravar) uma notificação para o dono da apólice, se ainda não existir uma igual
    /// (mesmo tipo e título). Devolve true se criou.</summary>
    Task<bool> NotificarAsync(Apolice apolice, TipoNotificacao tipo, string titulo, string mensagem, CancellationToken ct);

    /// <param name="criadaEm">Instante UTC a gravar (por omissão, agora).</param>
    Task<bool> NotificarAsync(Apolice apolice, TipoNotificacao tipo, string titulo, string mensagem, DateTime? criadaEm, CancellationToken ct);
}
