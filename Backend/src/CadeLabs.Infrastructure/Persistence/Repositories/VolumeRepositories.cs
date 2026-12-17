using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class TrabalhoRepository(AppDbContext context) : ITrabalhoRepository
{
    public Task<TrabalhoSegundoPlano?> GetByIdAsync(Guid id, CancellationToken ct) =>
        context.Trabalhos.FirstOrDefaultAsync(t => t.Id == id, ct);

    public Task<TrabalhoSegundoPlano?> GetByChaveAsync(string chave, CancellationToken ct) =>
        context.Trabalhos.FirstOrDefaultAsync(t => t.ChaveIdempotencia == chave, ct);

    public async Task<IReadOnlyList<TrabalhoSegundoPlano>> ListProntosAsync(DateTime agora, int maximo, CancellationToken ct) =>
        await context.Trabalhos
            .Where(t => (t.Estado == EstadoTrabalho.Pendente && (t.ProximaTentativa == null || t.ProximaTentativa <= agora))
                        || (t.Estado == EstadoTrabalho.EmCurso && t.BloqueadoAte != null && t.BloqueadoAte < agora))
            .OrderBy(t => t.ProximaTentativa).ThenBy(t => t.CreatedAt)
            .Take(maximo)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<TrabalhoSegundoPlano>> ListAsync(EstadoTrabalho? estado, DateTime? antesDe, Guid? antesDeId, int limite,
        CancellationToken ct)
    {
        var q = context.Trabalhos.AsNoTracking();
        if (estado is { } e) q = q.Where(t => t.Estado == e);
        if (antesDe is { } a && antesDeId is { } id)
            q = q.Where(t => t.CreatedAt < a || (t.CreatedAt == a && t.Id.CompareTo(id) < 0));
        return await q.OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.Id).Take(limite).ToListAsync(ct);
    }

    public async Task AddAsync(TrabalhoSegundoPlano trabalho, CancellationToken ct) => await context.Trabalhos.AddAsync(trabalho, ct);

    public async Task<bool> TentarGravarAsync(TrabalhoSegundoPlano trabalho, CancellationToken ct)
    {
        try
        {
            await context.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            foreach (var entry in context.ChangeTracker.Entries<TrabalhoSegundoPlano>().ToList()) entry.State = EntityState.Detached;
            return false;
        }
    }
}

public class RepositorioVolume(AppDbContext context) : IRepositorioVolume
{
    public async Task<IReadOnlyList<(Guid LocalId, Guid FonteId)>> ParesComObservacoesAsync(Guid? fonteId, Guid? localId, CancellationToken ct)
    {
        var q = context.ObservacoesPrecipitacao.AsNoTracking();
        if (fonteId is { } f) q = q.Where(o => o.FonteDadosId == f);
        if (localId is { } l) q = q.Where(o => o.LocalObservacaoId == l);
        var pares = await q.Select(o => new { o.LocalObservacaoId, o.FonteDadosId }).Distinct().ToListAsync(ct);
        return pares.Select(p => (p.LocalObservacaoId, p.FonteDadosId)).OrderBy(p => p.LocalObservacaoId).ToList();
    }

    public async Task<IReadOnlyList<ObservacaoLeve>> ObservacoesAsync(Guid localId, Guid fonteId, CancellationToken ct) =>
        await context.ObservacoesPrecipitacao.AsNoTracking()
            .Where(o => o.LocalObservacaoId == localId && o.FonteDadosId == fonteId)
            .Select(o => new ObservacaoLeve(o.FonteDadosId, o.LocalObservacaoId, o.VersaoId, o.Inicio, o.Fim, o.Granularidade, o.Milimetros, o.IngeridaEm, o.Qualidade, o.EstadoQualidade))
            .ToListAsync(ct);

    public async Task<IReadOnlyDictionary<Guid, EstadoVersao>> EstadosVersoesAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct) =>
        ids.Count == 0
            ? new Dictionary<Guid, EstadoVersao>()
            : await context.VersoesConjuntoDados.AsNoTracking().Where(v => ids.Contains(v.Id)).ToDictionaryAsync(v => v.Id, v => v.Estado, ct);

    public Task SubstituirAcumuladosAsync(Guid localId, Guid fonteId, IReadOnlyList<AcumuladoPentada> linhas, CancellationToken ct) =>
        context.Database.IsNpgsql()
            ? SubstituirAcumuladosCopyAsync(localId, fonteId, linhas, ct)
            : Substituir(context.AcumuladosPentada.Where(a => a.LocalObservacaoId == localId && a.FonteDadosId == fonteId), linhas, ct);

    /// <summary>
    /// Fecho dos dados (D5): no Postgres, apagar e voltar a escrever as pêntadas do par com COPY binário (sem o EF a seguir milhares
    /// de entidades), na mesma transacção. O cálculo continua em AcumuladoPentadaCalculator: as regras não mudam.
    /// </summary>
    private async Task SubstituirAcumuladosCopyAsync(Guid localId, Guid fonteId, IReadOnlyList<AcumuladoPentada> linhas, CancellationToken ct)
    {
        await context.ExecutarEmTransacaoAsync(async () =>
        {
            await context.AcumuladosPentada.Where(a => a.LocalObservacaoId == localId && a.FonteDadosId == fonteId).ExecuteDeleteAsync(ct);
            var conn = (Npgsql.NpgsqlConnection)context.Database.GetDbConnection();
            await using var copy = await conn.BeginBinaryImportAsync(
                "COPY acumulados_pentada (\"Id\",\"LocalObservacaoId\",\"FonteDadosId\",\"Inicio\",\"Fim\",\"PentadaDoAno\",\"Milimetros\"," +
                "\"DiasComDado\",\"DiasEsperados\",\"CompletudePct\",\"Publicada\",\"CalculadoEm\",\"CreatedAt\") FROM STDIN (FORMAT BINARY)", ct);
            foreach (var a in linhas)
            {
                await copy.StartRowAsync(ct);
                await copy.WriteAsync(a.Id, NpgsqlTypes.NpgsqlDbType.Uuid, ct);
                await copy.WriteAsync(a.LocalObservacaoId, NpgsqlTypes.NpgsqlDbType.Uuid, ct);
                await copy.WriteAsync(a.FonteDadosId, NpgsqlTypes.NpgsqlDbType.Uuid, ct);
                await copy.WriteAsync(a.Inicio, NpgsqlTypes.NpgsqlDbType.Date, ct);
                await copy.WriteAsync(a.Fim, NpgsqlTypes.NpgsqlDbType.Date, ct);
                await copy.WriteAsync(a.PentadaDoAno, NpgsqlTypes.NpgsqlDbType.Integer, ct);
                if (a.Milimetros is { } mm) await copy.WriteAsync(mm, NpgsqlTypes.NpgsqlDbType.Numeric, ct); else await copy.WriteNullAsync(ct);
                await copy.WriteAsync(a.DiasComDado, NpgsqlTypes.NpgsqlDbType.Integer, ct);
                await copy.WriteAsync(a.DiasEsperados, NpgsqlTypes.NpgsqlDbType.Integer, ct);
                await copy.WriteAsync(a.CompletudePct, NpgsqlTypes.NpgsqlDbType.Numeric, ct);
                await copy.WriteAsync(a.Publicada, NpgsqlTypes.NpgsqlDbType.Boolean, ct);
                await copy.WriteAsync(DateTime.SpecifyKind(a.CalculadoEm, DateTimeKind.Utc), NpgsqlTypes.NpgsqlDbType.TimestampTz, ct);
                await copy.WriteAsync(DateTime.SpecifyKind(a.CreatedAt, DateTimeKind.Utc), NpgsqlTypes.NpgsqlDbType.TimestampTz, ct);
            }
            await copy.CompleteAsync(ct);
        }, ct);
    }

    public async Task<IReadOnlyList<AcumuladoPentada>> AcumuladosAsync(Guid localId, Guid fonteId, int anoInicio, int anoFim, CancellationToken ct)
    {
        var de = new DateOnly(anoInicio, 1, 1);
        var ate = new DateOnly(anoFim, 12, 31);
        return await context.AcumuladosPentada.AsNoTracking()
            .Where(a => a.LocalObservacaoId == localId && a.FonteDadosId == fonteId && a.Inicio >= de && a.Inicio <= ate)
            .OrderBy(a => a.Inicio).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<(Guid LocalId, Guid FonteId)>> ParesComAcumuladosAsync(Guid? fonteId, Guid? localId, CancellationToken ct)
    {
        var q = context.AcumuladosPentada.AsNoTracking();
        if (fonteId is { } f) q = q.Where(o => o.FonteDadosId == f);
        if (localId is { } l) q = q.Where(o => o.LocalObservacaoId == l);
        var pares = await q.Select(o => new { o.LocalObservacaoId, o.FonteDadosId }).Distinct().ToListAsync(ct);
        return pares.Select(p => (p.LocalObservacaoId, p.FonteDadosId)).OrderBy(p => p.LocalObservacaoId).ToList();
    }

    public Task SubstituirClimatologiaAsync(Guid localId, Guid fonteId, int anoInicio, int anoFim, IReadOnlyList<ClimatologiaPentada> linhas,
        CancellationToken ct) =>
        Substituir(context.ClimatologiasPentada.Where(c => c.LocalObservacaoId == localId && c.FonteDadosId == fonteId
                                                           && c.AnoInicio == anoInicio && c.AnoFim == anoFim), linhas, ct);

    public async Task<IReadOnlyList<ClimatologiaPentada>> ClimatologiaAsync(Guid localId, Guid? fonteId, CancellationToken ct)
    {
        var q = context.ClimatologiasPentada.AsNoTracking().Where(c => c.LocalObservacaoId == localId);
        if (fonteId is { } f) q = q.Where(c => c.FonteDadosId == f);
        return await q.ToListAsync(ct);
    }

    /// <summary>Apaga e reescreve numa transacção. Em Postgres apaga com um DELETE só; no InMemory (testes) carrega e remove.</summary>
    private async Task Substituir<T>(IQueryable<T> antigas, IReadOnlyList<T> novas, CancellationToken ct) where T : class
    {
        await context.ExecutarEmTransacaoAsync(async () =>
        {
            if (context.Database.IsRelational()) await antigas.ExecuteDeleteAsync(ct);
            else context.RemoveRange(await antigas.ToListAsync(ct));
            await context.AddRangeAsync(novas, ct);
            await context.SaveChangesAsync(ct);
            context.ChangeTracker.Clear();
        }, ct);
    }
}

public class ConsultasVolume(AppDbContext context) : IConsultasVolume
{
    public async Task<IReadOnlyList<ObservacaoLeve>> JanelaAsync(Guid localId, Guid? fonteId, DateOnly inicio, DateOnly fim, CancellationToken ct)
    {
        var q = context.ObservacoesPrecipitacao.AsNoTracking()
            .Where(o => o.LocalObservacaoId == localId && o.Inicio >= inicio && o.Inicio <= fim);
        if (fonteId is { } f) q = q.Where(o => o.FonteDadosId == f);
        return await q.Select(o => new ObservacaoLeve(o.FonteDadosId, o.LocalObservacaoId, o.VersaoId, o.Inicio, o.Fim, o.Granularidade, o.Milimetros, o.IngeridaEm, o.Qualidade, o.EstadoQualidade))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<ObservacaoLeve>> MapaAsync(Guid fonteId, DateOnly inicio, DateOnly fim, CancellationToken ct) =>
        await context.ObservacoesPrecipitacao.AsNoTracking()
            .Where(o => o.FonteDadosId == fonteId && o.Inicio >= inicio && o.Inicio <= fim)
            .Select(o => new ObservacaoLeve(o.FonteDadosId, o.LocalObservacaoId, o.VersaoId, o.Inicio, o.Fim, o.Granularidade, o.Milimetros, o.IngeridaEm, o.Qualidade, o.EstadoQualidade))
            .ToListAsync(ct);

    private IQueryable<ObservacaoPrecipitacao> Filtro(Guid? fonteId, Guid? localId, DateOnly inicio, DateOnly fim)
    {
        var q = context.ObservacoesPrecipitacao.AsNoTracking().Where(o => o.Inicio >= inicio && o.Inicio <= fim);
        if (fonteId is { } f) q = q.Where(o => o.FonteDadosId == f);
        if (localId is { } l) q = q.Where(o => o.LocalObservacaoId == l);
        return q;
    }

    /// <summary>Só observações cujo ficheiro de origem tem uso Livre (sem ficheiro conhecido conta como restrito).</summary>
    public IAsyncEnumerable<LinhaExportacao> ExportarAsync(Guid? fonteId, Guid? localId, DateOnly inicio, DateOnly fim, CancellationToken ct) =>
        (from o in Filtro(fonteId, localId, inicio, fim)
         join fi in context.FicheirosRecebidos on o.HashOrigem equals fi.Hash
         where fi.UsoPermitido == UsoPermitido.Livre
         join fo in context.FontesDados on o.FonteDadosId equals fo.Id
         join v in context.VersoesConjuntoDados on o.VersaoId equals v.Id
         join l in context.LocaisObservacao on o.LocalObservacaoId equals l.Id
         orderby fo.Codigo, l.Codigo, o.Inicio, v.Versao
         select new LinhaExportacao(fo.Codigo, v.Versao, l.Codigo, l.Tipo.ToString(), l.Latitude, l.Longitude, o.Inicio, o.Fim,
             o.Granularidade, o.Milimetros, o.Qualidade, o.HashOrigem))
        .AsAsyncEnumerable();

    public async Task<int> ContarRestritasAsync(Guid? fonteId, Guid? localId, DateOnly inicio, DateOnly fim, CancellationToken ct) =>
        await Filtro(fonteId, localId, inicio, fim)
            .CountAsync(o => !context.FicheirosRecebidos.Any(fi => fi.Hash == o.HashOrigem && fi.UsoPermitido == UsoPermitido.Livre), ct);
}
