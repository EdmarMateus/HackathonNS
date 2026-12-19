using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Application.Calculators;

public enum OrigemDia
{
    Principal = 1,
    /// <summary>Falha da fonte principal preenchida com o CHIRPS calibrado.</summary>
    Preenchido = 2,
    /// <summary>Em falta nas duas fontes. Nunca é zero.</summary>
    EmFalta = 3,
    /// <summary>Como <see cref="EmFalta"/>, mas com um valor recebido que está em quarentena.</summary>
    Quarentena = 4
}

/// <summary>Um dia da série do índice. <paramref name="ConfirmacaoMm"/>: a mesma data na fonte de confirmação.</summary>
public record DiaIndice(DateOnly Data, decimal? Mm, OrigemDia Origem, decimal? ConfirmacaoMm = null);

/// <summary>Limites de A.5 e A.7, lidos dos parâmetros.</summary>
public record RegrasIndice(int ConsolidacaoDias, int EsperaMaxDias, decimal FaltasMaxPct, int FalhaMaxDias, decimal PreenchimentoMaxPct);

/// <summary>Qualidade da fonte principal (A.7). <paramref name="Problemas"/> vazio: serve para pagar sem Operador.</summary>
public record QualidadeIndice(int Dias, int EmFalta, decimal FaltasPct, int MaiorFalhaDias, decimal PreenchidosPct, int SemValor, int EmQuarentena, IReadOnlyList<string> Problemas);

public enum FaseIndice
{
    [System.ComponentModel.Description("Por iniciar")] PorIniciar = 1,
    [System.ComponentModel.Description("Em curso")] EmCurso = 2,
    /// <summary>O período acabou; os dados ainda não estão consolidados.</summary>
    [System.ComponentModel.Description("À espera da consolidação")] EmConsolidacao = 3,
    /// <summary>Passou a consolidação, mas a fonte principal ainda não enviou o fim do período.</summary>
    [System.ComponentModel.Description("À espera de dados")] AguardaDados = 4,
    [System.ComponentModel.Description("Terminado")] Final = 5,
    /// <summary>A fonte principal não chegou no prazo: usa-se a de confirmação, com validação do Operador.</summary>
    [System.ComponentModel.Description("Com a fonte de confirmação")] Contingencia = 6
}

/// <summary>O que já se pode decidir sobre uma campanha. <paramref name="Nivel"/> nulo: acabou sem evento.</summary>
public record DeterminacaoIndice(FaseIndice Fase, DateOnly Ate, decimal ChuvaMm, decimal? ConfirmacaoIndicePct, NivelIndice? Nivel, QualidadeIndice Qualidade);

/// <summary>Série diária do índice (Anexo A.5 e A.7): preenchimento, qualidade e quando se determina um evento. Funções puras.</summary>
public static class SerieIndice
{
    /// <summary>Valores que ficam em quarentena até o INAMET os confirmar (A.7).</summary>
    public static bool Implausivel(decimal mm, decimal maximoDiarioMm) => mm < 0m || mm > maximoDiarioMm;

    /// <summary>
    /// Junta as fontes dia a dia. Uma falha da principal é preenchida com o satélite × <paramref name="factor"/>; sem satélite fica em falta.
    /// </summary>
    public static IReadOnlyList<DiaIndice> Montar(DateOnly inicio, DateOnly ate, IReadOnlyDictionary<DateOnly, decimal> principal, IReadOnlySet<DateOnly> quarentena,
        Func<DateOnly, decimal?> satelite, decimal factor, bool satelitePrincipal)
    {
        var r = new List<DiaIndice>();
        for (var d = inicio; d <= ate; d = d.AddDays(1))
        {
            // Quando a principal já é o satélite não há segunda fonte: nem preenche nem confirma.
            var sat = satelitePrincipal ? null : satelite(d);
            r.Add(principal.TryGetValue(d, out var mm) ? new(d, mm, OrigemDia.Principal, sat)
                : sat is { } s ? new(d, Arredondamento.MmGuardado(s * factor), OrigemDia.Preenchido, s)
                : new(d, null, quarentena.Contains(d) ? OrigemDia.Quarentena : OrigemDia.EmFalta));
        }
        return r;
    }

    /// <summary>Razão entre as médias decendiais da estação e do satélite, nos decêndios em que a estação tem todos os dias; 1 sem dados comuns.</summary>
    public static decimal FactorDecendial(IReadOnlyDictionary<DateOnly, decimal> estacao, Func<DateOnly, decimal?> satelite)
    {
        decimal somaEstacao = 0m, somaSatelite = 0m;
        foreach (var g in estacao.GroupBy(x => (x.Key.Year, x.Key.Month, Decendio: Math.Min((x.Key.Day - 1) / 10, 2))))
        {
            var dias = g.Key.Decendio < 2 ? 10 : DateTime.DaysInMonth(g.Key.Year, g.Key.Month) - 20;
            if (g.Count() != dias) continue;
            var sat = g.Select(x => satelite(x.Key)).ToList();
            if (sat.Any(s => s is null)) continue;
            somaEstacao += g.Sum(x => x.Value);
            somaSatelite += sat.Sum(s => s!.Value);
        }
        return somaEstacao <= 0m || somaSatelite <= 0m ? 1m : somaEstacao / somaSatelite;
    }

    public static QualidadeIndice Qualidade(IReadOnlyList<DiaIndice> dias, RegrasIndice r)
    {
        int falta = 0, seguidos = 0, maior = 0, preenchidos = 0, semValor = 0, quarentena = 0;
        foreach (var d in dias)
        {
            if (d.Origem == OrigemDia.Principal) { seguidos = 0; continue; }
            falta++;
            maior = Math.Max(maior, ++seguidos);
            if (d.Origem == OrigemDia.Preenchido) preenchidos++; else semValor++;
            if (d.Origem == OrigemDia.Quarentena) quarentena++;
        }
        decimal Pct(int n) => dias.Count == 0 ? 0m : 100m * n / dias.Count;
        var problemas = new List<string>();
        if (Pct(falta) > r.FaltasMaxPct) problemas.Add(Texto($"Faltam {Pct(falta):0.#} % dos dias na fonte principal (máximo {r.FaltasMaxPct:0.##} %)."));
        if (maior > r.FalhaMaxDias) problemas.Add($"Há uma falha de {maior} dias seguidos na fonte principal (máximo {r.FalhaMaxDias}).");
        if (Pct(preenchidos) > r.PreenchimentoMaxPct) problemas.Add(Texto($"{Pct(preenchidos):0.#} % dos dias foram preenchidos com satélite (máximo {r.PreenchimentoMaxPct:0.##} %)."));
        if (semValor > 0) problemas.Add($"{semValor} {(semValor == 1 ? "dia não tem" : "dias não têm")} valor em nenhuma fonte{(quarentena > 0 ? $" ({quarentena} em quarentena)" : "")}.");
        return new(dias.Count, falta, Math.Round(Pct(falta), 1), maior, Math.Round(Pct(preenchidos), 1), semValor, quarentena, problemas);
    }

    public static decimal Acumulado(IEnumerable<DiaIndice> dias) => dias.Sum(d => d.Mm ?? 0m);

    /// <summary>Índice da fonte de confirmação face à sua própria normal; nulo se lhe faltar algum dia.</summary>
    public static decimal? IndiceConfirmacao(IReadOnlyList<DiaIndice> dias, decimal? normalConfirmacaoMm) =>
        normalConfirmacaoMm is > 0m && dias.Count > 0 && dias.All(d => d.ConfirmacaoMm is not null)
            ? TabelaIndice.Indice(dias.Sum(d => d.ConfirmacaoMm!.Value), normalConfirmacaoMm.Value) : null;

    public static FaseIndice Fase(IReadOnlyList<DiaIndice> dias, DateOnly inicio, DateOnly fim, RegrasIndice r, DateOnly hoje)
    {
        if (hoje < inicio) return FaseIndice.PorIniciar;
        if (hoje <= fim) return FaseIndice.EmCurso;
        if (hoje < fim.AddDays(r.ConsolidacaoDias)) return FaseIndice.EmConsolidacao;
        if (fim.DayNumber - UltimoPrincipal(dias, inicio).DayNumber <= r.FalhaMaxDias) return FaseIndice.Final;
        return hoje <= fim.AddDays(r.EsperaMaxDias) ? FaseIndice.AguardaDados : FaseIndice.Contingencia;
    }

    /// <summary>
    /// O que os dados consolidados já permitem decidir, ou nulo se ainda não se pode. O excesso determina-se assim que o índice passa um
    /// limite; a seca (e "sem evento") só no fim, com tudo consolidado.
    /// </summary>
    public static DeterminacaoIndice? Determinar(IReadOnlyList<DiaIndice> dias, DateOnly inicio, DateOnly fim, decimal normalMm, decimal? normalConfirmacaoMm,
        TabelaIndice tabela, RegrasIndice r, DateOnly hoje)
    {
        var fase = Fase(dias, inicio, fim, r, hoje);
        if (fase == FaseIndice.PorIniciar) return null;
        if (fase is FaseIndice.Final or FaseIndice.Contingencia)
        {
            var qualidade = Qualidade(dias, r);
            var confirmacao = IndiceConfirmacao(dias, normalConfirmacaoMm);
            if (fase == FaseIndice.Final)
            {
                var total = Acumulado(dias);
                return new(fase, fim, total, confirmacao, tabela.Avaliar(TabelaIndice.Indice(total, normalMm)), qualidade);
            }
            // Contingência: decide o índice da confirmação, expresso em mm da normal da apólice.
            return confirmacao is { } i ? new(fase, fim, Arredondamento.MmGuardado(i * normalMm / 100m), null, tabela.Avaliar(i), qualidade) : null;
        }
        var ultimo = UltimoPrincipal(dias, inicio);
        var consolidado = hoje.AddDays(-r.ConsolidacaoDias);
        var ate = consolidado < ultimo ? consolidado : ultimo;
        var ateHoje = dias.Where(d => d.Data <= ate).ToList();
        if (ateHoje.Count == 0) return null;
        var mm = Acumulado(ateHoje);
        return tabela.Avaliar(TabelaIndice.Indice(mm, normalMm)) is { Tipo: TipoEventoIndice.Excesso } n
            ? new(fase, ate, mm, IndiceConfirmacao(ateHoje, normalConfirmacaoMm), n, Qualidade(ateHoje, r)) : null;
    }

    private static DateOnly UltimoPrincipal(IReadOnlyList<DiaIndice> dias, DateOnly inicio) =>
        dias.LastOrDefault(d => d.Origem == OrigemDia.Principal)?.Data ?? inicio.AddDays(-1);

    /// <summary>SHA-256 do conjunto de dados: fonte, versão, normais e cada dia. Muda com qualquer valor.</summary>
    public static string Hash(string fonte, string versao, decimal normalMm, decimal? normalConfirmacaoMm, IEnumerable<DiaIndice> dias)
    {
        var t = new StringBuilder().Append(fonte).Append('|').Append(versao).Append('|').Append(N(normalMm)).Append('|').Append(N(normalConfirmacaoMm)).Append('\n');
        foreach (var d in dias)
            t.Append(d.Data.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append(';').Append(N(d.Mm)).Append(';').Append((int)d.Origem).Append(';').Append(N(d.ConfirmacaoMm)).Append('\n');
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(t.ToString()))).ToLowerInvariant();
    }

    private static string N(decimal? v) => v?.ToString("0.####", CultureInfo.InvariantCulture) ?? "";
    private static string Texto(FormattableString s) => s.ToString(CultureInfo.GetCultureInfo("pt-PT"));
}

/// <summary>Incoerências entre a chuva e o campo (A.5). Só avisam: o NDVI e o GGPEN nunca mudam o valor.</summary>
public static class RiscoBaseCalculator
{
    /// <param name="NdviAnomalia">Anomalia média do NDVI da parcela no período (negativa: pior do que o costume); nula sem dados.</param>
    /// <param name="LimiarAnomalia">Abaixo deste valor a vegetação está anormalmente fraca.</param>
    public static string? Avaliar(NivelIndice? nivel, decimal? NdviAnomalia, decimal LimiarAnomalia, bool alertaSecaGgpen)
    {
        var pt = CultureInfo.GetCultureInfo("pt-PT");
        if (nivel is { Tipo: TipoEventoIndice.Seca, Grau: >= 2 } && NdviAnomalia > LimiarAnomalia)
            return $"{nivel.Nome} pela chuva, mas o NDVI da parcela está normal (anomalia {NdviAnomalia.Value.ToString("+0.00;-0.00;0.00", pt)}): pode ter recebido sem ter perdas.";
        if (nivel is null && NdviAnomalia <= LimiarAnomalia)
            return $"Sem evento pela chuva, mas o NDVI da parcela está fraco (anomalia {NdviAnomalia.Value.ToString("+0.00;-0.00;0.00", pt)}): pode ter tido perdas sem receber.";
        return nivel is null && alertaSecaGgpen ? "Sem evento pela chuva, mas o GGPEN emitiu um alerta de seca na província durante o período." : null;
    }
}
