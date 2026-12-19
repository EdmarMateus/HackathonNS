using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class ObservacaoChuvaRepository(AppDbContext context) : IObservacaoChuvaRepository
{
    public Task<ObservacaoChuva?> GetByIdExternoAsync(OrigemDados fonte, string idExterno, CancellationToken ct) =>
        context.ObservacoesChuva.FirstOrDefaultAsync(o => o.Fonte == fonte && o.IdExterno == idExterno, ct);

    public Task<ObservacaoChuva?> GetAsync(Guid estacaoId, DateOnly data, CancellationToken ct) =>
        context.ObservacoesChuva.FirstOrDefaultAsync(o => o.EstacaoId == estacaoId && o.Data == data, ct);

    public async Task<IReadOnlyList<ObservacaoChuva>> ListAsync(Guid estacaoId, DateOnly de, DateOnly ate, CancellationToken ct) =>
        await context.ObservacoesChuva.AsNoTracking()
            .Where(o => o.EstacaoId == estacaoId && o.Data >= de && o.Data <= ate && !o.EmQuarentena)
            .OrderBy(o => o.Data)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<ObservacaoChuva>> ListQuarentenaAsync(Guid? estacaoId, CancellationToken ct) =>
        await context.ObservacoesChuva.AsNoTracking().Where(o => o.EmQuarentena && (estacaoId == null || o.EstacaoId == estacaoId))
            .OrderByDescending(o => o.Data).ToListAsync(ct);

    public Task<ObservacaoChuva?> GetByIdAsync(Guid id, CancellationToken ct) => context.ObservacoesChuva.FirstOrDefaultAsync(o => o.Id == id, ct);

    public void Remove(ObservacaoChuva observacao) => context.ObservacoesChuva.Remove(observacao);

    public async Task AddAsync(ObservacaoChuva observacao, CancellationToken ct) =>
        await context.ObservacoesChuva.AddAsync(observacao, ct);

    public Task<int> DeleteSimuladasAsync(Guid estacaoId, DateOnly de, DateOnly ate, CancellationToken ct) =>
        context.ObservacoesChuva
            .Where(o => o.EstacaoId == estacaoId && o.Fonte == OrigemDados.Simulada && o.Data >= de && o.Data <= ate)
            .ExecuteDeleteAsync(ct);
}
