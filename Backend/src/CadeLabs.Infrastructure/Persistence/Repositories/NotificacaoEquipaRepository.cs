using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class NotificacaoEquipaRepository(AppDbContext context) : INotificacaoEquipaRepository
{
    public Task<NotificacaoEquipa?> GetByIdAsync(Guid id, CancellationToken ct) =>
        context.NotificacoesEquipa.FirstOrDefaultAsync(n => n.Id == id, ct);

    public async Task<IReadOnlyList<NotificacaoEquipa>> ListAsync(Guid? inspectorId, bool soPorLer, int limite, CancellationToken ct) =>
        await context.NotificacoesEquipa.AsNoTracking().Where(n => n.InspectorId == inspectorId && (!soPorLer || !n.Lida))
            .OrderByDescending(n => n.CriadaEm).Take(limite).ToListAsync(ct);

    public async Task AddAsync(NotificacaoEquipa notificacao, CancellationToken ct) => await context.NotificacoesEquipa.AddAsync(notificacao, ct);
}
