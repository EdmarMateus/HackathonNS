using CadeLabs.Domain.Entities;

namespace CadeLabs.Domain.Interfaces;

public interface INotificacaoEquipaRepository
{
    Task<NotificacaoEquipa?> GetByIdAsync(Guid id, CancellationToken ct);
    /// <summary>As mais recentes primeiro. inspectorId null: as da equipa; senão só as desse Inspector.</summary>
    Task<IReadOnlyList<NotificacaoEquipa>> ListAsync(Guid? inspectorId, bool soPorLer, int limite, CancellationToken ct);
    Task AddAsync(NotificacaoEquipa notificacao, CancellationToken ct);
}
