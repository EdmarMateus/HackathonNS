using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class EventoSegurancaRepository(AppDbContext context) : IEventoSegurancaRepository
{
    public async Task AddAsync(EventoSeguranca evento, CancellationToken ct) => await context.EventosSeguranca.AddAsync(evento, ct);

    public async Task<IReadOnlyList<EventoSeguranca>> ListAsync(TipoEventoSeguranca? tipo, Guid? utilizadorId, int limite, CancellationToken ct)
    {
        var q = context.EventosSeguranca.AsNoTracking();
        if (tipo is { } t) q = q.Where(e => e.Tipo == t);
        if (utilizadorId is { } u) q = q.Where(e => e.UtilizadorId == u);
        return await q.OrderByDescending(e => e.Em).Take(limite).ToListAsync(ct);
    }
}
