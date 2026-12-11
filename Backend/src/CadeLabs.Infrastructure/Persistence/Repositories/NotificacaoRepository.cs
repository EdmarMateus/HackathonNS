using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class NotificacaoRepository(AppDbContext context) : INotificacaoRepository
{
    public async Task AddAsync(Notificacao notificacao, CancellationToken ct) =>
        await context.Notificacoes.AddAsync(notificacao, ct);
}
