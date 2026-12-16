using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class EventoSinistroRepository(AppDbContext context) : IEventoSinistroRepository
{
    private static readonly EstadoEventoSinistro[] Comprometidos =
        [EstadoEventoSinistro.Confirmado, EstadoEventoSinistro.EmRevisao, EstadoEventoSinistro.Aprovado, EstadoEventoSinistro.Pago];

    public Task<EventoSinistro?> GetByIdAsync(Guid id, CancellationToken ct) => context.EventosSinistro.FirstOrDefaultAsync(e => e.Id == id, ct);
    public Task<EventoSinistro?> GetByChaveAsync(string chave, CancellationToken ct) =>
        context.EventosSinistro.FirstOrDefaultAsync(e => e.ChaveIdempotencia == chave, ct);

    public async Task<IReadOnlyList<EventoSinistro>> ListAsync(Guid? apoliceId, EstadoEventoSinistro? estado, int limit, CancellationToken ct)
    {
        var q = context.EventosSinistro.AsNoTracking();
        if (apoliceId is not null) q = q.Where(e => e.ApoliceId == apoliceId);
        if (estado is not null) q = q.Where(e => e.Estado == estado);
        return await q.OrderByDescending(e => e.CreatedAt).Take(Math.Clamp(limit, 1, 500)).ToListAsync(ct);
    }

    public async Task<decimal> ComprometidoAsync(Guid apoliceId, CancellationToken ct) =>
        (await context.EventosSinistro.AsNoTracking().Where(e => e.ApoliceId == apoliceId && Comprometidos.Contains(e.Estado))
            .Select(e => e.ValorCalculado).ToListAsync(ct)).Sum();

    public async Task AddAsync(EventoSinistro evento, CancellationToken ct) => await context.EventosSinistro.AddAsync(evento, ct);
    public async Task AddDecisaoAsync(DecisaoOperador decisao, CancellationToken ct) => await context.DecisoesOperador.AddAsync(decisao, ct);
    public async Task<IReadOnlyList<DecisaoOperador>> ListDecisoesAsync(Guid eventoId, CancellationToken ct) =>
        await context.DecisoesOperador.AsNoTracking().Where(d => d.EventoSinistroId == eventoId).OrderBy(d => d.DecididoEm).ToListAsync(ct);
}
