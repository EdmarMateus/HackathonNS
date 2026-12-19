using CadeLabs.Application.Calculators;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Parametros;
using CadeLabs.Application.Subscricao;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

/// <summary>Só para os cenários [DEMO]: o dia em que se avalia e, se preciso, a série em vez da gravada. Nunca vem de um pedido da API.</summary>
/// <param name="Principal">Chuva diária da fonte principal; nulo: a série real.</param>
/// <param name="Fonte">Fonte a gravar na evidência em vez da principal (DEMO, na chuva injectada).</param>
/// <param name="ConfirmacaoRazao">Fonte de confirmação ÷ principal, quando o cenário a fornece (1 = iguais); nulo: o CHIRPS real.</param>
public record SimulacaoEvento(DateOnly Hoje, IReadOnlyDictionary<DateOnly, decimal>? Principal = null, decimal? ConfirmacaoRazao = null, string? Nota = null, string? Fonte = null);

/// <summary>Evidência de um evento (A.6): o conjunto de dados que o produziu.</summary>
public record EvidenciaIndice(string Fonte, string Versao, DateTime ExtraidoEm, decimal NormalMm, string? FonteConfirmacao, decimal? NormalConfirmacaoMm,
    decimal FactorCalibracao, bool Simulada, string? Nota, IReadOnlyList<DiaIndice> Dias)
{
    public string Hash() => SerieIndice.Hash(Fonte, Versao, NormalMm, NormalConfirmacaoMm, Dias);
}

public interface ISerieIndiceService
{
    /// <summary>Série do período da apólice até <paramref name="hoje"/>, com as falhas preenchidas e a fonte de confirmação.</summary>
    Task<EvidenciaIndice> LerAsync(CondicoesApolice condicoes, Guid? estacaoId, DateOnly hoje, SimulacaoEvento? simulacao, CancellationToken ct);
    Task<RegrasIndice> RegrasAsync(CancellationToken ct);
}

/// <summary>
/// Lê a série diária que decide uma apólice (A.5 e A.7). Estação: leituras do INAMET; célula: CHIRPS. A confirmação de uma estação é o
/// CHIRPS no mesmo sítio (diário se estiver gravado, senão o mensal repartido pelos dias); uma célula não tem segunda fonte.
/// </summary>
public class SerieIndiceService(IRiscoRepository series, IObservacaoChuvaRepository leituras, ICamadasPiloto camadas, IParametroActuarialRepository parametros, IClock clock,
    IFonteDadosRepository? fontes = null, IObservacaoPrecipitacaoRepository? observacoes = null) : ISerieIndiceService
{
    private const string Chirps = CatalogoFontes.Chirps;

    public async Task<RegrasIndice> RegrasAsync(CancellationToken ct)
    {
        var p = await LeitorParametros.ObterAsync(parametros, [CodigosParametros.EventoConsolidacaoDias, CodigosParametros.EventoEsperaMaxDias,
            CodigosParametros.IndiceFaltasMaxPct, CodigosParametros.IndiceFalhaMaxDias, CodigosParametros.IndicePreenchimentoMaxPct], clock.Hoje, ct);
        return new((int)p[CodigosParametros.EventoConsolidacaoDias].Valor, (int)p[CodigosParametros.EventoEsperaMaxDias].Valor, p[CodigosParametros.IndiceFaltasMaxPct].Valor,
            (int)p[CodigosParametros.IndiceFalhaMaxDias].Valor, p[CodigosParametros.IndicePreenchimentoMaxPct].Valor);
    }

    public async Task<EvidenciaIndice> LerAsync(CondicoesApolice c, Guid? estacaoId, DateOnly hoje, SimulacaoEvento? simulacao, CancellationToken ct)
    {
        var p = await LeitorParametros.ObterAsync(parametros, [CodigosParametros.QualidadeMaxDiarioMm, CodigosParametros.SerieAnoInicio, CodigosParametros.SerieAnoFim,
            CodigosParametros.NormalAnoInicio, CodigosParametros.NormalAnoFim, CodigosParametros.RiscoFaltasMaxPct], clock.Hoje, ct);
        var maximo = p[CodigosParametros.QualidadeMaxDiarioMm].Valor;
        var ate = hoje < c.PeriodoFim ? hoje : c.PeriodoFim;
        var r = c.Referencia;
        var estacao = r.LocalId;

        var diario = await DiarioAsync(estacao, c.PeriodoInicio, ate, ct);
        decimal? Mensal(int ano, int mes) => camadas.ChuvaMensal(r.Latitude, r.Longitude, ano, mes);
        decimal? Satelite(DateOnly d) => diario.TryGetValue(d, out var mm) ? mm : Mensal(d.Year, d.Month) / DateTime.DaysInMonth(d.Year, d.Month);

        var principal = new Dictionary<DateOnly, decimal>();
        var quarentena = new HashSet<DateOnly>();
        bool simulada = simulacao?.Principal is not null;
        var versao = new List<string>();
        if (simulacao?.Principal is { } dada)
        {
            foreach (var (d, mm) in dada.Where(x => x.Key >= c.PeriodoInicio && x.Key <= ate))
                if (SerieIndice.Implausivel(mm, maximo)) quarentena.Add(d); else principal[d] = Arredondamento.MmGuardado(mm);
            versao.Add("demonstração");
        }
        else
        {
            if (estacao is { } id)
            {
                foreach (var (d, mm) in await series.SerieDiariaAsync(id, c.PeriodoInicio, ate, ct)) principal[d] = mm;
                if (principal.Count > 0) versao.Add($"INAMET {await series.VersaoSerieAsync(id, ct)}");
            }
            else
            {
                for (var d = c.PeriodoInicio; d <= ate; d = d.AddDays(1))
                    if (Satelite(d) is { } mm) principal[d] = Arredondamento.MmGuardado(mm);
                if (principal.Count > 0) versao.Add($"CHIRPS {camadas.VersaoChirps}");
            }
            if (estacaoId is { } e)
            {
                // Leituras que chegaram pela API: as mais recentes valem; uma em quarentena não conta.
                var vivas = await leituras.ListAsync(e, c.PeriodoInicio, ate, ct);
                foreach (var o in vivas) principal[o.Data] = o.Milimetros;
                foreach (var o in (await leituras.ListQuarentenaAsync(e, ct)).Where(o => !principal.ContainsKey(o.Data))) quarentena.Add(o.Data);
                simulada = vivas.Any(o => o.Fonte == OrigemDados.Simulada);
                if (vivas.Count > 0) versao.Add($"API {vivas.Count}-{vivas.Max(o => o.RecebidoEm):yyyyMMddHHmmss}");
            }
        }

        // O factor de calibração só é preciso se houver falhas para preencher (lê a série toda da estação).
        var factor = 1m;
        var haFalhas = estacao is not null && Enumerable.Range(0, Math.Max(0, ate.DayNumber - c.PeriodoInicio.DayNumber + 1)).Any(i => !principal.ContainsKey(c.PeriodoInicio.AddDays(i)));
        if (haFalhas)
            factor = SerieIndice.FactorDecendial(await series.SerieDiariaAsync(estacao!.Value, new DateOnly((int)p[CodigosParametros.SerieAnoInicio].Valor, 1, 1),
                new DateOnly((int)p[CodigosParametros.SerieAnoFim].Valor, 12, 31), ct), d => Mensal(d.Year, d.Month) / DateTime.DaysInMonth(d.Year, d.Month));

        decimal? normalConfirmacao = null;
        var confirma = estacao is not null || simulacao?.ConfirmacaoRazao is not null;
        if (confirma && simulacao?.ConfirmacaoRazao is null)
        {
            var periodo = new Domain.Regras.PeriodoCobertura(new(c.PeriodoInicio.Month, c.PeriodoInicio.Day), new(c.PeriodoFim.Month, c.PeriodoFim.Day));
            var anos = RiscoCalculator.AcumularMensal(Mensal, periodo, (int)p[CodigosParametros.SerieAnoInicio].Valor, (int)p[CodigosParametros.SerieAnoFim].Valor, p[CodigosParametros.RiscoFaltasMaxPct].Valor)
                .Where(a => a.Mm is not null && a.Ano >= p[CodigosParametros.NormalAnoInicio].Valor && a.Ano <= p[CodigosParametros.NormalAnoFim].Valor).ToList();
            if (anos.Count > 0) normalConfirmacao = Arredondamento.MmGuardado(anos.Average(a => a.Mm!.Value));
        }

        var dias = SerieIndice.Montar(c.PeriodoInicio, ate, principal, quarentena, Satelite, factor, estacao is null);
        if (simulacao?.ConfirmacaoRazao is { } razao)
        {
            normalConfirmacao = c.NormalMm;
            dias = dias.Select(d => d with { ConfirmacaoMm = d.Mm * razao }).ToList();
        }
        dias = dias.Select(d => d with { ConfirmacaoMm = d.ConfirmacaoMm is { } v ? Arredondamento.MmGuardado(v) : null }).ToList();
        if (normalConfirmacao is not null) versao.Add($"{Chirps} {(simulacao?.ConfirmacaoRazao is null ? camadas.VersaoChirps : "demonstração")}");
        return new(simulacao?.Fonte ?? c.FontePrincipal, string.Join("; ", versao.Distinct()), clock.AgoraUtc, c.NormalMm, confirma ? Chirps : null, normalConfirmacao, factor, simulada, simulacao?.Nota, dias);
    }

    /// <summary>CHIRPS diário gravado no local da estação, se houver.</summary>
    private async Task<IReadOnlyDictionary<DateOnly, decimal>> DiarioAsync(Guid? localId, DateOnly ini, DateOnly fim, CancellationToken ct)
    {
        if (localId is not { } id || fontes is null || observacoes is null) return new Dictionary<DateOnly, decimal>();
        var ids = (await fontes.ListAsync(ct)).Where(f => f.Codigo.StartsWith(CatalogoFontes.Chirps, StringComparison.OrdinalIgnoreCase)).Select(f => f.Id).ToList();
        if (ids.Count == 0) return new Dictionary<DateOnly, decimal>();
        return (await observacoes.ListAsync(ids, [id], ini, fim, ct))
            .Where(o => o.Granularidade == Granularidade.Diaria && o.Milimetros is not null && o.EstadoQualidade == EstadoQualidadeObservacao.Valida)
            .GroupBy(o => o.Inicio).ToDictionary(g => g.Key, g => g.MaxBy(o => o.IngeridaEm)!.Milimetros!.Value);
    }
}
