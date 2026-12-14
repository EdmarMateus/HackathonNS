using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class EventoRecebidoRepository(AppDbContext context) : IEventoRecebidoRepository
{
    public Task<EventoRecebido?> GetAsync(OrigemDados fonte, TipoEvento tipo, string descricao, CancellationToken ct) =>
        context.EventosRecebidos.FirstOrDefaultAsync(e => e.Fonte == fonte && e.Tipo == tipo && e.Descricao == descricao, ct);

    public async Task<IReadOnlyList<EventoRecebido>> ListRecentesAsync(int limite, CancellationToken ct) =>
        await context.EventosRecebidos.AsNoTracking()
            .OrderByDescending(e => e.RecebidoEm)
            .Take(limite)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<EventoRecebido>> ListAsync(OrigemDados fonte, TipoEvento tipo, Provincia provincia, DateTime desde, CancellationToken ct) =>
        await context.EventosRecebidos.AsNoTracking()
            .Where(e => e.Fonte == fonte && e.Tipo == tipo && e.Provincia == provincia && e.RecebidoEm >= desde)
            .OrderBy(e => e.RecebidoEm)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<EventoRecebido>> ListByProvinciaAsync(Provincia provincia, DateTime desde, int limite, CancellationToken ct) =>
        await context.EventosRecebidos.AsNoTracking()
            .Where(e => e.Provincia == provincia && e.RecebidoEm >= desde)
            .OrderByDescending(e => e.RecebidoEm)
            .Take(limite)
            .ToListAsync(ct);

    public async Task AddAsync(EventoRecebido evento, CancellationToken ct) =>
        await context.EventosRecebidos.AddAsync(evento, ct);
}
