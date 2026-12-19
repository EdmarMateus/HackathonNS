using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class MissaoRepository(AppDbContext context) : IMissaoRepository
{
    public Task<Missao?> GetByIdAsync(Guid id, CancellationToken ct) => context.Missoes.FirstOrDefaultAsync(m => m.Id == id, ct);

    public async Task<IReadOnlyList<Missao>> ListAsync(Guid? inspectorId, EstadoMissao? estado, TipoMissao? tipo, Guid? parcelaId,
        int limite, CancellationToken ct)
    {
        var q = context.Missoes.AsNoTracking();
        if (inspectorId is { } i) q = q.Where(m => m.InspectorId == i);
        if (estado is { } e) q = q.Where(m => m.Estado == e);
        if (tipo is { } t) q = q.Where(m => m.Tipo == t);
        if (parcelaId is { } p) q = q.Where(m => m.ParcelaId == p);
        return await q.OrderByDescending(m => m.CreatedAt).ThenBy(m => m.Id).Take(limite).ToListAsync(ct);
    }

    public async Task AddAsync(Missao missao, CancellationToken ct) => await context.Missoes.AddAsync(missao, ct);

    public Task<Missao?> GetPorCasoAsync(Guid casoId, CancellationToken ct) =>
        context.Missoes.Where(m => m.CasoId == casoId).OrderBy(m => m.Estado == EstadoMissao.Cancelada).ThenByDescending(m => m.CreatedAt)
            .FirstOrDefaultAsync(ct);

    public Task<Missao?> GetPorPropostaAsync(Guid propostaId, CancellationToken ct) =>
        context.Missoes.Where(m => m.PropostaId == propostaId).OrderBy(m => m.Estado == EstadoMissao.Cancelada).ThenByDescending(m => m.CreatedAt)
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<Missao>> ListPorPropostasAsync(IReadOnlyCollection<Guid> propostaIds, CancellationToken ct) =>
        await context.Missoes.AsNoTracking()
            .Where(m => m.PropostaId != null && propostaIds.Contains(m.PropostaId.Value) && m.Estado != EstadoMissao.Cancelada).ToListAsync(ct);
}
