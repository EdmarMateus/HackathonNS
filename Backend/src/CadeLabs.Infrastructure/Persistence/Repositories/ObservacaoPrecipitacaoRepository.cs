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

    public async Task<int> MarcarZerosAsync(Guid loteImportacaoId, IReadOnlyCollection<DateOnly> dias, Domain.Enums.QualidadeObservacao qualidade,
        CancellationToken ct)
    {
        if (dias.Count == 0) return 0;
        var conjunto = dias.ToHashSet();
        var doLote = await context.ObservacoesPrecipitacao
            .Where(o => o.LoteImportacaoId == loteImportacaoId && o.Granularidade == Domain.Enums.Granularidade.Diaria && o.Milimetros == 0m)
            .ToListAsync(ct);
        var marcadas = 0;
        foreach (var o in doLote.Where(o => conjunto.Contains(o.Inicio) && o.Qualidade != qualidade))
        {
            o.Qualidade = qualidade;
            marcadas++;
        }
        return marcadas;
    }
}
