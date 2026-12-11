using CadeLabs.Domain.Entities;

namespace CadeLabs.Domain.Interfaces;

public interface INotificacaoRepository
{
    Task AddAsync(Notificacao notificacao, CancellationToken ct);
}
