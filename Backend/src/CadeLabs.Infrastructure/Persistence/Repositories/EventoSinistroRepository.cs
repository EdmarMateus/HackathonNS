using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;
using CadeLabs.Domain.Regras;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class EventoSinistroRepository(AppDbContext context) : IEventoSinistroRepository
{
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

    public async Task<(decimal Seca, decimal Excesso)> JaPagoAsync(Guid apoliceId, CancellationToken ct)
    {
        var pagos = await context.EventosSinistro.AsNoTracking()
            .Where(e => e.ApoliceId == apoliceId && (e.Estado == EstadoEventoSinistro.Aprovado || e.Estado == EstadoEventoSinistro.Pago)
                        && !context.PagamentosIndemnizacao.Any(p => p.EventoSinistroId == e.Id && p.Estado == EstadoPagamentoIndemnizacao.Rejeitada))
            .Select(e => new { e.Tipo, e.ValorCalculado }).ToListAsync(ct);
        // Um evento antigo sem tipo conta como seca: o produto antigo só tinha seca na maior parte dos casos e o total conta sempre.
        return (pagos.Where(p => p.Tipo != TipoEventoIndice.Excesso).Sum(p => p.ValorCalculado),
            pagos.Where(p => p.Tipo == TipoEventoIndice.Excesso).Sum(p => p.ValorCalculado));
    }

    public async Task<IReadOnlyList<EventoSinistro>> ListRiscoBaseAsync(int limit, CancellationToken ct) =>
        await context.EventosSinistro.AsNoTracking().Where(e => e.AlertaRiscoBase != null).OrderByDescending(e => e.CreatedAt).Take(limit).ToListAsync(ct);

    public async Task AddDuplicadoAsync(PedidoDuplicado duplicado, CancellationToken ct) => await context.PedidosDuplicados.AddAsync(duplicado, ct);

    public async Task<IReadOnlyList<PedidoDuplicado>> ListDuplicadosAsync(int limit, CancellationToken ct) =>
        await context.PedidosDuplicados.AsNoTracking().OrderByDescending(d => d.RecebidoEm).Take(limit).ToListAsync(ct);

    public async Task AddAsync(EventoSinistro evento, CancellationToken ct) => await context.EventosSinistro.AddAsync(evento, ct);
    public async Task AddDecisaoAsync(DecisaoOperador decisao, CancellationToken ct) => await context.DecisoesOperador.AddAsync(decisao, ct);
    public async Task<IReadOnlyList<DecisaoOperador>> ListDecisoesAsync(Guid eventoId, CancellationToken ct) =>
        await context.DecisoesOperador.AsNoTracking().Where(d => d.EventoSinistroId == eventoId).OrderBy(d => d.DecididoEm).ToListAsync(ct);
}
