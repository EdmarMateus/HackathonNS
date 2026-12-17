using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class DadosQualidadeRepository(AppDbContext context) : IDadosQualidadeRepository
{
    public async Task AddConflitoAsync(ConflitoObservacao conflito, CancellationToken ct) => await context.ConflitosObservacao.AddAsync(conflito, ct);

    public Task<bool> ExisteConflitoAsync(Guid observacaoId, string hashOrigemNovo, CancellationToken ct) =>
        context.ConflitosObservacao.AnyAsync(c => c.ObservacaoId == observacaoId && c.HashOrigemNovo == hashOrigemNovo, ct);

    public Task<ConflitoObservacao?> GetConflitoAsync(Guid id, CancellationToken ct) => context.ConflitosObservacao.FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task<IReadOnlyList<ConflitoObservacao>> ListConflitosAsync(EstadoConflitoObservacao? estado, int limite, CancellationToken ct)
    {
        var q = context.ConflitosObservacao.AsNoTracking();
        if (estado is { } e) q = q.Where(c => c.Estado == e);
        return await q.OrderByDescending(c => c.CreatedAt).ThenBy(c => c.Id).Take(limite).ToListAsync(ct);
    }

    public Task<int> ContarConflitosAsync(EstadoConflitoObservacao estado, CancellationToken ct) =>
        context.ConflitosObservacao.CountAsync(c => c.Estado == estado, ct);

    public async Task<IReadOnlyList<ObservacaoPrecipitacao>> ObservacoesParaQualidadeAsync(Guid? fonteId, Guid? localId, DateOnly? desde, CancellationToken ct)
    {
        var q = context.ObservacoesPrecipitacao.Where(o => o.Granularidade == Granularidade.Diaria);
        if (fonteId is { } f) q = q.Where(o => o.FonteDadosId == f);
        if (localId is { } l) q = q.Where(o => o.LocalObservacaoId == l);
        if (desde is { } d) q = q.Where(o => o.Inicio >= d);
        return await q.OrderBy(o => o.FonteDadosId).ThenBy(o => o.LocalObservacaoId).ThenBy(o => o.Inicio).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<ObservacaoPrecipitacao>> ObservacoesParaQualidadeLeituraAsync(Guid? fonteId, Guid? localId, DateOnly? desde, CancellationToken ct)
    {
        var q = context.ObservacoesPrecipitacao.AsNoTracking().Where(o => o.Granularidade == Granularidade.Diaria);
        if (fonteId is { } f) q = q.Where(o => o.FonteDadosId == f);
        if (localId is { } l) q = q.Where(o => o.LocalObservacaoId == l);
        if (desde is { } d) q = q.Where(o => o.Inicio >= d);
        return await q.OrderBy(o => o.FonteDadosId).ThenBy(o => o.LocalObservacaoId).ThenBy(o => o.Inicio).ToListAsync(ct);
    }

    public async Task GravarQualidadeAsync(IReadOnlyList<ObservacaoPrecipitacao> alteradas, CancellationToken ct)
    {
        if (alteradas.Count == 0) return;
        if (!context.Database.IsNpgsql())
        {
            // Outras bases (testes em memória): as não acompanhadas passam a sê-lo como alteradas; o SaveChanges grava-as.
            foreach (var o in alteradas)
                if (context.Entry(o).State == EntityState.Detached) context.ObservacoesPrecipitacao.Update(o);
            return;
        }
        await context.ExecutarEmTransacaoAsync(async () =>
        {
            var conn = (Npgsql.NpgsqlConnection)context.Database.GetDbConnection();
            await context.Database.ExecuteSqlRawAsync(
                "CREATE TEMP TABLE IF NOT EXISTS stg_qualidade (id uuid NOT NULL, estado varchar(20) NOT NULL, motivo varchar(300)) ON COMMIT DROP", ct);
            await using (var copy = await conn.BeginBinaryImportAsync("COPY stg_qualidade (id, estado, motivo) FROM STDIN (FORMAT BINARY)", ct))
            {
                foreach (var o in alteradas)
                {
                    await copy.StartRowAsync(ct);
                    await copy.WriteAsync(o.Id, NpgsqlTypes.NpgsqlDbType.Uuid, ct);
                    await copy.WriteAsync(o.EstadoQualidade.ToString(), NpgsqlTypes.NpgsqlDbType.Varchar, ct);
                    if (o.MotivoQualidade is { } m) await copy.WriteAsync(m, NpgsqlTypes.NpgsqlDbType.Varchar, ct); else await copy.WriteNullAsync(ct);
                }
                await copy.CompleteAsync(ct);
            }
            await context.Database.ExecuteSqlRawAsync(
                "UPDATE observacoes_precipitacao o SET \"EstadoQualidade\" = s.estado, \"MotivoQualidade\" = s.motivo " +
                "FROM stg_qualidade s WHERE o.\"Id\" = s.id", ct);
            await context.Database.ExecuteSqlRawAsync("DROP TABLE stg_qualidade", ct);
        }, ct);
        // Já gravadas: o SaveChanges seguinte não as volta a escrever uma a uma.
        foreach (var o in alteradas)
            if (context.Entry(o).State != EntityState.Detached) context.Entry(o).State = EntityState.Unchanged;
    }

    public Task<ObservacaoPrecipitacao?> GetObservacaoAsync(Guid id, CancellationToken ct) =>
        context.ObservacoesPrecipitacao.FirstOrDefaultAsync(o => o.Id == id, ct);

    public async Task<IReadOnlyList<ResumoSerieObservacoes>> ResumoSeriesAsync(DateOnly desde, CancellationToken ct)
    {
        var janela = await context.ObservacoesPrecipitacao.AsNoTracking()
            .Where(o => o.Granularidade == Granularidade.Diaria && o.Inicio >= desde)
            .GroupBy(o => new { o.FonteDadosId, o.LocalObservacaoId })
            .Select(g => new
            {
                g.Key.FonteDadosId, g.Key.LocalObservacaoId,
                ComValor = g.Count(o => o.Milimetros != null && o.EstadoQualidade != EstadoQualidadeObservacao.Rejeitada),
                Suspeitas = g.Count(o => o.EstadoQualidade == EstadoQualidadeObservacao.Suspeita),
                Rejeitadas = g.Count(o => o.EstadoQualidade == EstadoQualidadeObservacao.Rejeitada)
            }).ToListAsync(ct);
        // Última data e ingestão de toda a série (não só da janela): uma estação parada há meses tem de aparecer.
        var ultimas = await context.ObservacoesPrecipitacao.AsNoTracking()
            .Where(o => o.Granularidade == Granularidade.Diaria && o.Milimetros != null)
            .GroupBy(o => new { o.FonteDadosId, o.LocalObservacaoId })
            .Select(g => new { g.Key.FonteDadosId, g.Key.LocalObservacaoId, Ultima = g.Max(o => o.Inicio), Ingestao = g.Max(o => o.IngeridaEm) })
            .ToListAsync(ct);
        var porPar = janela.ToDictionary(j => (j.FonteDadosId, j.LocalObservacaoId));
        return ultimas.Select(u =>
        {
            var j = porPar.GetValueOrDefault((u.FonteDadosId, u.LocalObservacaoId));
            return new ResumoSerieObservacoes(u.FonteDadosId, u.LocalObservacaoId, j?.ComValor ?? 0, j?.Suspeitas ?? 0, j?.Rejeitadas ?? 0,
                u.Ultima, u.Ingestao);
        }).ToList();
    }

    public async Task<IReadOnlyDictionary<EstadoQualidadeObservacao, int>> TotaisPorEstadoAsync(CancellationToken ct)
    {
        var l = await context.ObservacoesPrecipitacao.AsNoTracking().GroupBy(o => o.EstadoQualidade)
            .Select(g => new { g.Key, N = g.Count() }).ToListAsync(ct);
        return Enum.GetValues<EstadoQualidadeObservacao>().ToDictionary(e => e, e => l.FirstOrDefault(x => x.Key == e)?.N ?? 0);
    }

    public Task<int> ContarSimuladasAsync(Guid localId, IReadOnlyCollection<Guid> fonteIds, DateOnly inicio, DateOnly fim, CancellationToken ct) =>
        context.ObservacoesPrecipitacao.CountAsync(o => o.LocalObservacaoId == localId && fonteIds.Contains(o.FonteDadosId)
            && o.Inicio >= inicio && o.Fim <= fim && o.OrigemDados == OrigensObservacao.Simulada, ct);

    public async Task<IReadOnlyDictionary<Guid, DateTime>> UltimaIngestaoPorFonteAsync(CancellationToken ct) =>
        (await context.ObservacoesPrecipitacao.AsNoTracking().GroupBy(o => o.FonteDadosId)
            .Select(g => new { g.Key, Ultima = g.Max(o => o.IngeridaEm) }).ToListAsync(ct))
        .ToDictionary(x => x.Key, x => x.Ultima);

    public Task<DateTime?> UltimoTrabalhoConcluidoAsync(TipoTrabalho tipo, CancellationToken ct) =>
        context.Trabalhos.AsNoTracking().Where(t => t.Tipo == tipo && t.Estado == EstadoTrabalho.Concluido)
            .MaxAsync(t => t.TerminadoEm, ct);

    public Task<IndiceVegetacao?> GetIndiceAsync(string idExterno, CancellationToken ct) =>
        context.IndicesVegetacao.FirstOrDefaultAsync(i => i.IdExterno == idExterno, ct);

    public async Task AddIndiceAsync(IndiceVegetacao indice, CancellationToken ct) => await context.IndicesVegetacao.AddAsync(indice, ct);

    public async Task<IReadOnlyList<IndiceVegetacao>> ListIndicesAsync(Guid? parcelaId, Provincia? provincia, DateOnly? desde, DateOnly? ate, CancellationToken ct)
    {
        var q = context.IndicesVegetacao.AsNoTracking();
        if (parcelaId is { } p) q = q.Where(i => i.ParcelaId == p);
        if (provincia is { } pv) q = q.Where(i => i.Provincia == pv);
        if (desde is { } d) q = q.Where(i => i.Data >= d);
        if (ate is { } a) q = q.Where(i => i.Data <= a);
        return await q.OrderBy(i => i.Data).Take(1000).ToListAsync(ct);
    }

    public Task<AreaAgricola?> GetAreaAsync(string idExterno, CancellationToken ct) =>
        context.AreasAgricolas.FirstOrDefaultAsync(a => a.IdExterno == idExterno, ct);

    public async Task AddAreaAsync(AreaAgricola area, CancellationToken ct) => await context.AreasAgricolas.AddAsync(area, ct);

    public async Task<IReadOnlyList<AreaAgricola>> ListAreasAsync(Provincia? provincia, CancellationToken ct) =>
        await context.AreasAgricolas.AsNoTracking().Where(a => provincia == null || a.Provincia == provincia).OrderBy(a => a.Nome).ToListAsync(ct);

    public Task<TemperaturaObservada?> GetTemperaturaAsync(Guid estacaoId, DateOnly data, CancellationToken ct) =>
        context.TemperaturasObservadas.FirstOrDefaultAsync(t => t.EstacaoId == estacaoId && t.Data == data, ct);

    public async Task AddTemperaturaAsync(TemperaturaObservada t, CancellationToken ct) => await context.TemperaturasObservadas.AddAsync(t, ct);

    public async Task<IReadOnlyList<TemperaturaObservada>> ListTemperaturasAsync(Guid estacaoId, DateOnly desde, DateOnly ate, CancellationToken ct) =>
        await context.TemperaturasObservadas.AsNoTracking().Where(t => t.EstacaoId == estacaoId && t.Data >= desde && t.Data <= ate)
            .OrderBy(t => t.Data).ToListAsync(ct);
}
