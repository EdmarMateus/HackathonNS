using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class NotificacaoRepository(AppDbContext context) : INotificacaoRepository
{
    public Task<Notificacao?> GetByIdAsync(Guid id, CancellationToken ct) =>
        context.Notificacoes.FirstOrDefaultAsync(n => n.Id == id, ct);

    public async Task<IReadOnlyList<Notificacao>> ListAsync(Guid agricultorId, DateTime? desde, CancellationToken ct) =>
        await context.Notificacoes.AsNoTracking()
            .Where(n => n.AgricultorId == agricultorId && (desde == null || n.CriadaEm >= desde))
            .OrderByDescending(n => n.CriadaEm)
            .ToListAsync(ct);

    public async Task<bool> ExistsAsync(Guid agricultorId, Guid? apoliceId, TipoNotificacao tipo, string titulo, CancellationToken ct) =>
        // inclui as ainda não gravadas (Local), para não duplicar dentro do mesmo pedido
        context.Notificacoes.Local.Any(n => n.AgricultorId == agricultorId && n.ApoliceId == apoliceId && n.Tipo == tipo && n.Titulo == titulo)
        || await context.Notificacoes.AnyAsync(n => n.AgricultorId == agricultorId && n.ApoliceId == apoliceId && n.Tipo == tipo && n.Titulo == titulo, ct);

    public async Task AddAsync(Notificacao notificacao, CancellationToken ct) =>
        await context.Notificacoes.AddAsync(notificacao, ct);
}
