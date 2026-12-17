using NpgsqlTypes;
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

    /// <summary>
    /// F4: no PostgreSQL, COPY binário directo para observacoes_precipitacao, na transacção em curso (sem o EF a seguir milhares de
    /// entidades: 12 700 linhas passaram de ~9 s para menos de 1 s). As regras (duplicados, conflitos, quarentena) já correram antes.
    /// </summary>
    public async Task AddRangeAsync(IReadOnlyList<ObservacaoPrecipitacao> observacoes, CancellationToken ct)
    {
        if (observacoes.Count == 0) return;
        if (!context.Database.IsNpgsql())
        {
            await context.ObservacoesPrecipitacao.AddRangeAsync(observacoes, ct);
            await context.SaveChangesAsync(ct);
            return;
        }
        await context.ExecutarEmTransacaoAsync(async () =>
        {
            var conn = (Npgsql.NpgsqlConnection)context.Database.GetDbConnection();
            await using var copy = await conn.BeginBinaryImportAsync(
                "COPY observacoes_precipitacao (\"Id\",\"FonteDadosId\",\"VersaoId\",\"LocalObservacaoId\",\"Inicio\",\"Fim\",\"Granularidade\"," +
                "\"Milimetros\",\"Qualidade\",\"IngeridaEm\",\"HashOrigem\",\"HashBruto\",\"LoteImportacaoId\",\"EstadoQualidade\",\"ValorBruto\"," +
                "\"UnidadeOriginal\",\"CodigoFalta\",\"LinhaOrigem\",\"OrigemDados\",\"CreatedAt\") FROM STDIN (FORMAT BINARY)", ct);
            foreach (var o in observacoes)
            {
                await copy.StartRowAsync(ct);
                await copy.WriteAsync(o.Id, NpgsqlDbType.Uuid, ct);
                await copy.WriteAsync(o.FonteDadosId, NpgsqlDbType.Uuid, ct);
                await copy.WriteAsync(o.VersaoId, NpgsqlDbType.Uuid, ct);
                await copy.WriteAsync(o.LocalObservacaoId, NpgsqlDbType.Uuid, ct);
                await copy.WriteAsync(o.Inicio, NpgsqlDbType.Date, ct);
                await copy.WriteAsync(o.Fim, NpgsqlDbType.Date, ct);
                await copy.WriteAsync(o.Granularidade.ToString(), NpgsqlDbType.Varchar, ct);
                if (o.Milimetros is { } mm) await copy.WriteAsync(mm, NpgsqlDbType.Numeric, ct); else await copy.WriteNullAsync(ct);
                await copy.WriteAsync(o.Qualidade.ToString(), NpgsqlDbType.Varchar, ct);
                await copy.WriteAsync(DateTime.SpecifyKind(o.IngeridaEm, DateTimeKind.Utc), NpgsqlDbType.TimestampTz, ct);
                await copy.WriteAsync(o.HashOrigem, NpgsqlDbType.Varchar, ct);
                await copy.WriteAsync(o.HashBruto, NpgsqlDbType.Varchar, ct);
                if (o.LoteImportacaoId is { } lote) await copy.WriteAsync(lote, NpgsqlDbType.Uuid, ct); else await copy.WriteNullAsync(ct);
                await copy.WriteAsync(o.EstadoQualidade.ToString(), NpgsqlDbType.Varchar, ct);
                await Texto(copy, o.ValorBruto, ct);
                await Texto(copy, o.UnidadeOriginal, ct);
                await Texto(copy, o.CodigoFalta, ct);
                await Texto(copy, o.LinhaOrigem, ct);
                await copy.WriteAsync(o.OrigemDados, NpgsqlDbType.Varchar, ct);
                await copy.WriteAsync(DateTime.SpecifyKind(o.CreatedAt, DateTimeKind.Utc), NpgsqlDbType.TimestampTz, ct);
            }
            await copy.CompleteAsync(ct);
        }, ct);
    }

    private static async Task Texto(Npgsql.NpgsqlBinaryImporter copy, string? valor, CancellationToken ct)
    {
        if (valor is null) await copy.WriteNullAsync(ct); else await copy.WriteAsync(valor, NpgsqlDbType.Varchar, ct);
    }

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
