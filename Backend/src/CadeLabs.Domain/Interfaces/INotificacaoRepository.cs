using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Interfaces;

public interface INotificacaoRepository
{
    Task<Notificacao?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Notificacao>> ListAsync(Guid agricultorId, DateTime? desde, CancellationToken ct);
    Task<bool> ExistsAsync(Guid agricultorId, Guid? apoliceId, TipoNotificacao tipo, string titulo, CancellationToken ct);
    Task AddAsync(Notificacao notificacao, CancellationToken ct);
}
