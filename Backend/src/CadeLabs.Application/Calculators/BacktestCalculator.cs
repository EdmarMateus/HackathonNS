using CadeLabs.Domain.Regras;

namespace CadeLabs.Application.Calculators;

/// <summary>Um ano do backtest: chuva e normal da janela (nulas = ano sem dados completos).</summary>
public record AnoBacktest(int Ano, decimal? ChuvaMm, decimal? NormalMm);

public record AnoBacktestResultado(int Ano, decimal? ChuvaMm, decimal? NormalMm, decimal? PctNormal, int? Nivel, decimal CapitalPct);

/// <param name="FrequenciaPct">Anos em que este foi o pior nível atingido ÷ anos com dados.</param>
/// <param name="IcMinPct">Intervalo de Wilson a 95 %.</param>
public record FrequenciaNivel(int Nivel, decimal LimitePctNormal, decimal CapitalPct, int Anos, decimal FrequenciaPct, decimal IcMinPct, decimal IcMaxPct,
    decimal ProbabilidadeAssumidaPct);

/// <param name="PerdaEmpiricaPct">Σ frequência × % do capital (perda esperada observada, % do capital).</param>
/// <param name="PerdaAssumidaPct">Σ probabilidade × % do capital (a dos parâmetros NIVEL_*).</param>
/// <param name="PremioPct">Perda assumida × (1 + carregamento).</param>
/// <param name="LossRatio">Perda empírica ÷ prémio (nula se o prémio for 0).</param>
public record ResultadoBacktest(int AnosPedidos, int AnosComDados, IReadOnlyList<AnoBacktestResultado> PorAno, IReadOnlyList<FrequenciaNivel> Niveis,
    decimal PerdaEmpiricaPct, decimal PerdaAssumidaPct, decimal PremioPct, decimal? LossRatio, IReadOnlyList<string> Avisos, string Metodo);

/// <summary>
/// Backtest histórico (fecho dos dados, D9), puro: para cada ano, chuva da janela ÷ normal → pior nível atingido (chuva ≤ limite % da
/// normal); frequências com intervalo de Wilson; perda esperada empírica contra a assumida; AMOSTRA_PEQUENA abaixo de anosMinimos.
/// </summary>
public static class BacktestCalculator
{
    public const string AmostraPequena = "AMOSTRA_PEQUENA";
    public const string Metodo =
        "Por ano: chuva da janela (pêntadas completas) ÷ normal (P50 da climatologia) × 100; o nível é o mais severo com chuva ≤ limite % da normal. " +
        "Frequência = anos no nível ÷ anos com dados (Wilson 95 %). Perda empírica = Σ frequência × % do capital; assumida = Σ probabilidade × % do capital.";

    public static ResultadoBacktest Calcular(IReadOnlyList<AnoBacktest> anos, IReadOnlyList<NivelSeveridade> niveis, decimal carregamentoPct, int anosMinimos)
    {
        var ordenados = NivelSeveridade.Validar(niveis);
        var porAno = anos.OrderBy(a => a.Ano).Select(a =>
        {
            if (a.ChuvaMm is not { } c || a.NormalMm is not { } n || n <= 0) return new AnoBacktestResultado(a.Ano, a.ChuvaMm, a.NormalMm, null, null, 0m);
            var pct = Math.Round(c / n * 100m, 2, MidpointRounding.AwayFromZero);
            var nivel = ordenados.Where(x => pct <= x.LimitePctNormal).OrderByDescending(x => x.Nivel).FirstOrDefault();
            return new AnoBacktestResultado(a.Ano, c, n, pct, nivel?.Nivel, nivel?.CapitalPct ?? 0m);
        }).ToList();
        var validos = porAno.Count(a => a.PctNormal is not null);
        var freq = ordenados.Select(x =>
        {
            var k = porAno.Count(a => a.Nivel == x.Nivel);
            var (min, max) = validos == 0 ? (0m, 0m) : QualidadeDadosCalculator.Wilson(k, validos);
            return new FrequenciaNivel(x.Nivel, x.LimitePctNormal, x.CapitalPct, k, validos == 0 ? 0m : Math.Round(k * 100m / validos, 2, MidpointRounding.AwayFromZero),
                min, max, x.ProbabilidadePct);
        }).ToList();
        var empirica = validos == 0 ? 0m : Math.Round(porAno.Sum(a => a.CapitalPct) / validos, 4, MidpointRounding.AwayFromZero);
        var assumida = Math.Round(ordenados.Sum(x => x.ProbabilidadePct * x.CapitalPct / 100m), 4, MidpointRounding.AwayFromZero);
        var premio = Math.Round(assumida * (1m + carregamentoPct / 100m), 4, MidpointRounding.AwayFromZero);
        var avisos = new List<string>();
        if (validos < anosMinimos)
            avisos.Add($"{AmostraPequena}: {validos} anos com dados (mínimo {anosMinimos}, CALIBRACAO_ANOS_MIN). Frequências pouco fiáveis: ver os intervalos.");
        if (validos < porAno.Count)
            avisos.Add($"{porAno.Count - validos} anos sem pêntadas completas na janela ou sem normal: ficam fora (nunca contam como zero).");
        return new ResultadoBacktest(porAno.Count, validos, porAno, freq, empirica, assumida, premio,
            premio == 0 ? null : Math.Round(empirica / premio, 4, MidpointRounding.AwayFromZero), avisos, Metodo);
    }

    /// <summary>Métricas de calibração de uma série de pares (A, B): viés, RMSE, correlação e concordância na detecção de pêntadas secas.</summary>
    public static MetricasCalibracao Metricas(IReadOnlyList<(decimal A, decimal B)> pares, decimal limiarSecoMm)
    {
        if (pares.Count == 0) return new MetricasCalibracao(0, null, null, null, null, null);
        var vies = pares.Average(p => p.A - p.B);
        var rmse = (decimal)Math.Sqrt((double)pares.Average(p => (p.A - p.B) * (p.A - p.B)));
        double? corr = null;
        if (pares.Count >= 3)
        {
            var ma = pares.Average(p => (double)p.A); var mb = pares.Average(p => (double)p.B);
            var cov = pares.Sum(p => ((double)p.A - ma) * ((double)p.B - mb));
            var va = pares.Sum(p => Math.Pow((double)p.A - ma, 2)); var vb = pares.Sum(p => Math.Pow((double)p.B - mb, 2));
            corr = va > 0 && vb > 0 ? Math.Round(cov / Math.Sqrt(va * vb), 4) : null;
        }
        var iguais = pares.Count(p => (p.A <= limiarSecoMm) == (p.B <= limiarSecoMm));
        var secosRef = pares.Count(p => p.B <= limiarSecoMm);
        var detectados = pares.Count(p => p.B <= limiarSecoMm && p.A <= limiarSecoMm);
        return new MetricasCalibracao(pares.Count, Math.Round(vies, 2, MidpointRounding.AwayFromZero), Math.Round(rmse, 2, MidpointRounding.AwayFromZero),
            corr, Math.Round(iguais * 100m / pares.Count, 1, MidpointRounding.AwayFromZero),
            secosRef == 0 ? null : Math.Round(detectados * 100m / secosRef, 1, MidpointRounding.AwayFromZero));
    }
}

/// <param name="ConcordanciaPct">Pêntadas em que as duas fontes dizem o mesmo (seca ou não) ÷ pares.</param>
/// <param name="DeteccaoPct">Das pêntadas secas na referência (INAMET), as que a fonte também viu secas (POD).</param>
public record MetricasCalibracao(int Pares, decimal? ViesMm, decimal? RmseMm, double? Correlacao, decimal? ConcordanciaPct, decimal? DeteccaoPct);
