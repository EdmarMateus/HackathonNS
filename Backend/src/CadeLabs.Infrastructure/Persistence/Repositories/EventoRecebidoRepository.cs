using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class EventoRecebidoRepository(AppDbContext context) : IEventoRecebidoRepository
{
    public Task<EventoRecebido?> GetAsync(FonteDados fonte, TipoEvento tipo, string descricao, CancellationToken ct) =>
        context.EventosRecebidos.FirstOrDefaultAsync(e => e.Fonte == fonte && e.Tipo == tipo && e.Descricao == descricao, ct);

    public async Task<IReadOnlyList<EventoRecebido>> ListRecentesAsync(int limite, CancellationToken ct) =>
        await context.EventosRecebidos.AsNoTracking()
            .OrderByDescending(e => e.RecebidoEm)
            .Take(limite)
            .ToListAsync(ct);

    public async Task AddAsync(EventoRecebido evento, CancellationToken ct) =>
        await context.EventosRecebidos.AddAsync(evento, ct);
}
