using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class ObservacaoPrecipitacaoRepository(AppDbContext context) : IObservacaoPrecipitacaoRepository
{
    public Task<ObservacaoPrecipitacao?> GetAsync(Guid versaoId, Guid localId, DateOnly inicio, DateOnly fim, CancellationToken ct) =>
        context.ObservacoesPrecipitacao.AsNoTracking().FirstOrDefaultAsync(o =>
            o.VersaoId == versaoId && o.LocalObservacaoId == localId && o.Inicio == inicio && o.Fim == fim, ct);

    public async Task<IReadOnlyList<ObservacaoPrecipitacao>> ListAsync(Guid localId, DateOnly inicio, DateOnly fim, CancellationToken ct) =>
        await context.ObservacoesPrecipitacao.AsNoTracking()
            .Where(o => o.LocalObservacaoId == localId && o.Inicio <= fim && o.Fim >= inicio)
            .OrderBy(o => o.Inicio).ThenBy(o => o.FonteDadosId)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<ObservacaoPrecipitacao>> ListAsync(IReadOnlyCollection<Guid> fonteIds, IReadOnlyCollection<Guid> localIds,
        DateOnly inicio, DateOnly fim, CancellationToken ct) =>
        await context.ObservacoesPrecipitacao.AsNoTracking()
            .Where(o => fonteIds.Contains(o.FonteDadosId) && localIds.Contains(o.LocalObservacaoId) && o.Inicio <= fim && o.Fim >= inicio)
            .OrderBy(o => o.Inicio).ThenBy(o => o.FonteDadosId)
            .ToListAsync(ct);

    public async Task AddAsync(ObservacaoPrecipitacao observacao, CancellationToken ct) =>
        await context.ObservacoesPrecipitacao.AddAsync(observacao, ct);

    public Task<int> CountByLoteAsync(Guid loteImportacaoId, CancellationToken ct) =>
        context.ObservacoesPrecipitacao.CountAsync(o => o.LoteImportacaoId == loteImportacaoId, ct);

    public async Task<int> RemoveByLoteAsync(Guid loteImportacaoId, CancellationToken ct)
    {
        var doLote = await context.ObservacoesPrecipitacao.Where(o => o.LoteImportacaoId == loteImportacaoId).ToListAsync(ct);
        context.ObservacoesPrecipitacao.RemoveRange(doLote);
        return doLote.Count;
    }
}
