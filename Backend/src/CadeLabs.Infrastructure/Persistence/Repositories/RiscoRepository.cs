using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;
using CadeLabs.Domain.Regras;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class RiscoRepository(AppDbContext db) : IRiscoRepository
{
    /// <summary>As leituras do INAMET contam mesmo com a fonte inactiva: "activa" só diz se recebe dados novos.</summary>
    private IQueryable<ObservacaoPrecipitacao> Leituras() =>
        from o in db.ObservacoesPrecipitacao.AsNoTracking()
        join f in db.FontesDados on o.FonteDadosId equals f.Id
        where f.Codigo == CatalogoFontes.Inamet && o.Granularidade == Granularidade.Diaria && o.OrigemDados != OrigensObservacao.Simulada
        select o;

    private IQueryable<ObservacaoPrecipitacao> Serie() =>
        Leituras().Where(o => o.Milimetros != null && o.EstadoQualidade == EstadoQualidadeObservacao.Valida);

    public async Task<IReadOnlyList<LocalObservacao>> EstacoesComSerieAsync(CancellationToken ct) =>
        await db.LocaisObservacao.AsNoTracking()
            .Where(l => l.Tipo == TipoLocalObservacao.Estacao && l.Estado == EstadoLocalObservacao.Validado && Serie().Any(o => o.LocalObservacaoId == l.Id))
            .OrderBy(l => l.Codigo).ToListAsync(ct);

    public async Task<IReadOnlyList<ResumoSerieEstacao>> ResumoSeriesAsync(CancellationToken ct)
    {
        // Um dia com várias versões conta uma vez.
        var validos = (await Serie().GroupBy(o => o.LocalObservacaoId).Select(g => new { g.Key, N = g.Select(o => o.Inicio).Distinct().Count() }).ToListAsync(ct))
            .ToDictionary(x => x.Key, x => x.N);
        return (await Leituras().GroupBy(o => o.LocalObservacaoId)
                .Select(g => new { g.Key, Primeira = g.Min(o => o.Inicio), Ultima = g.Max(o => o.Inicio), N = g.Select(o => o.Inicio).Distinct().Count() }).ToListAsync(ct))
            .Select(x => new ResumoSerieEstacao(x.Key, x.Primeira, x.Ultima, x.N, validos.GetValueOrDefault(x.Key))).ToList();
    }

    public async Task<IReadOnlyDictionary<DateOnly, decimal>> SerieDiariaAsync(Guid localId, DateOnly inicio, DateOnly fim, CancellationToken ct)
    {
        var r = new Dictionary<DateOnly, decimal>();
        // Com várias versões do mesmo dia vale a mais recente, também quando diz que o dia está em falta ou em quarentena.
        foreach (var o in await Leituras().Where(o => o.LocalObservacaoId == localId && o.Inicio >= inicio && o.Inicio <= fim)
                     .OrderBy(o => o.IngeridaEm).Select(o => new { o.Inicio, Mm = o.MilimetrosCalibrados ?? o.Milimetros, o.EstadoQualidade }).ToListAsync(ct))
            if (o.Mm is { } mm && o.EstadoQualidade == EstadoQualidadeObservacao.Valida) r[o.Inicio] = mm; else r.Remove(o.Inicio);
        return r;
    }

    public async Task<string> VersaoSerieAsync(Guid localId, CancellationToken ct)
    {
        var v = await Serie().Where(o => o.LocalObservacaoId == localId).GroupBy(_ => 1)
            .Select(g => new { N = g.Count(), Em = g.Max(o => o.IngeridaEm) }).FirstOrDefaultAsync(ct);
        return v is null ? "sem-dados" : $"{v.N}-{v.Em:yyyyMMddHHmmss}";
    }

    public Task<RiscoLocalizacao?> GetAsync(string referencia, Cultura cultura, string periodo, string versaoParametros, string versaoDados, CancellationToken ct) =>
        db.RiscosLocalizacao.AsNoTracking().FirstOrDefaultAsync(r => r.ReferenciaCodigo == referencia && r.Cultura == cultura && r.Periodo == periodo
            && r.VersaoParametros == versaoParametros && r.VersaoDados == versaoDados, ct);

    public async Task<IReadOnlyList<RiscoLocalizacao>> ListAsync(string versaoParametros, CancellationToken ct) =>
        await db.RiscosLocalizacao.AsNoTracking().Where(r => r.VersaoParametros == versaoParametros)
            .OrderBy(r => r.Provincia).ThenBy(r => r.ReferenciaCodigo).ToListAsync(ct);

    public async Task AddAsync(RiscoLocalizacao risco, CancellationToken ct) => await db.RiscosLocalizacao.AddAsync(risco, ct);

    public void Esquecer(RiscoLocalizacao risco) => db.Entry(risco).State = EntityState.Detached;

    public async Task<IReadOnlyList<LinhaAcumulacao>> AcumulacaoAsync(DateOnly periodoInicio, Guid? excepto, CancellationToken ct)
    {
        var apolices = await db.Apolices.AsNoTracking()
            .Where(a => !a.Numero.StartsWith(MarcaDemo.Apolice) && a.PeriodoInicio == periodoInicio && a.CelulaCodigo != null && a.ProvinciaRisco != null
                        && (a.Estado == EstadoApolice.Activa || a.Estado == EstadoApolice.AguardaPagamento))
            .Select(a => new { a.CelulaCodigo, a.ProvinciaRisco, a.Capital }).ToListAsync(ct);
        var propostas = await db.Propostas.AsNoTracking()
            .Where(p => (p.Referencia == null || !p.Referencia.StartsWith(MarcaDemo.Proposta)) && p.PeriodoInicio == periodoInicio && p.CelulaCodigo != null && p.ProvinciaRisco != null && p.Id != excepto
                        && (p.Estado == EstadoProposta.PremioPendente || p.Estado == EstadoProposta.ProntaAEmitir))
            .Select(p => new { p.CelulaCodigo, p.ProvinciaRisco, p.Capital }).ToListAsync(ct);
        return apolices.Concat(propostas).GroupBy(x => (Celula: x.CelulaCodigo!, Provincia: x.ProvinciaRisco!.Value))
            .Select(g => new LinhaAcumulacao(g.Key.Celula, g.Key.Provincia, g.Sum(x => x.Capital), g.Count()))
            .OrderByDescending(x => x.Capital).ToList();
    }

    public async Task<IReadOnlyList<Endosso>> ListEndossosAsync(Guid apoliceId, CancellationToken ct) =>
        await db.Endossos.AsNoTracking().Where(e => e.ApoliceId == apoliceId).OrderBy(e => e.Numero).ToListAsync(ct);

    public async Task AddEndossoAsync(Endosso endosso, CancellationToken ct) => await db.Endossos.AddAsync(endosso, ct);
}
