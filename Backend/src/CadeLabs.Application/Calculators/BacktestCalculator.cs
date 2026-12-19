using CadeLabs.Domain.Regras;

namespace CadeLabs.Application.Calculators;

/// <summary>Um ano do backtest: chuva e normal da janela (nulas = ano sem dados completos).</summary>
public record AnoBacktest(int Ano, decimal? ChuvaMm, decimal? NormalMm);

public record AnoBacktestResultado(int Ano, decimal? ChuvaMm, decimal? NormalMm, decimal? PctNormal, string? Nivel, decimal CapitalPct);

/// <param name="FrequenciaPct">Anos em que este foi o nível mais grave atingido ÷ anos com dados.</param>
/// <param name="IcMinPct">Intervalo de Wilson a 95 %.</param>
public record FrequenciaNivel(string Nivel, decimal LimitePctNormal, decimal CapitalPct, int Anos, decimal FrequenciaPct, decimal IcMinPct, decimal IcMaxPct);

/// <param name="PerdaEsperadaPct">Média da % do capital paga por ano.</param>
/// <param name="DesvioPadraoPct">Desvio-padrão populacional da mesma série (como em A.2).</param>
public record ResultadoBacktest(int AnosPedidos, int AnosComDados, IReadOnlyList<AnoBacktestResultado> PorAno, IReadOnlyList<FrequenciaNivel> Niveis,
    decimal PerdaEsperadaPct, decimal DesvioPadraoPct, IReadOnlyList<string> Avisos, string Metodo);

/// <summary>
/// Backtest histórico (fecho dos dados, D9), puro: aplica a tabela de A.5 ao índice de cada ano numa janela qualquer de pêntadas;
/// frequências com intervalo de Wilson; AMOSTRA_PEQUENA abaixo de anosMinimos. O risco que conta para vender é o de CalculoRisco.
/// </summary>
public static class BacktestCalculator
{
    public const string AmostraPequena = "AMOSTRA_PEQUENA";
    public const string Metodo =
        "Por ano: chuva da janela (pêntadas completas) ÷ normal (P50 da climatologia) × 100; aplica-se a tabela de indemnizações em vigor. " +
        "Frequência = anos no nível ÷ anos com dados (Wilson 95 %). Perda esperada = média da % do capital paga por ano.";

    public static ResultadoBacktest Calcular(IReadOnlyList<AnoBacktest> anos, TabelaIndice tabela, int anosMinimos)
    {
        var porAno = anos.OrderBy(a => a.Ano).Select(a =>
        {
            if (a.ChuvaMm is not { } c || a.NormalMm is not { } n || n <= 0) return new AnoBacktestResultado(a.Ano, a.ChuvaMm, a.NormalMm, null, null, 0m);
            var pct = TabelaIndice.Indice(c, n);
            var nivel = tabela.Avaliar(pct);
            return new AnoBacktestResultado(a.Ano, c, n, Math.Round(pct, 2, MidpointRounding.AwayFromZero), nivel?.Nome, nivel?.IndemnizacaoPct ?? 0m);
        }).ToList();
        var comDados = porAno.Where(a => a.PctNormal is not null).ToList();
        var validos = comDados.Count;
        var freq = tabela.Seca.Concat(tabela.Excesso).Select(x =>
        {
            var k = porAno.Count(a => a.Nivel == x.Nome);
            var (min, max) = validos == 0 ? (0m, 0m) : QualidadeDadosCalculator.Wilson(k, validos);
            return new FrequenciaNivel(x.Nome, x.LimitePct, x.IndemnizacaoPct, k, validos == 0 ? 0m : Math.Round(k * 100m / validos, 2, MidpointRounding.AwayFromZero), min, max);
        }).ToList();
        var (media, desvio) = validos == 0 ? (0m, 0m) : RiscoCalculator.MediaEDesvio(comDados.Select(a => a.CapitalPct).ToList());
        var avisos = new List<string>();
        if (validos < anosMinimos)
            avisos.Add($"{AmostraPequena}: {validos} anos com dados (mínimo {anosMinimos}, CALIBRACAO_ANOS_MIN). Frequências pouco fiáveis: ver os intervalos.");
        if (validos < porAno.Count)
            avisos.Add($"{porAno.Count - validos} anos sem pêntadas completas na janela ou sem normal: ficam fora (nunca contam como zero).");
        return new ResultadoBacktest(porAno.Count, validos, porAno, freq, Math.Round(media, 4), Math.Round(desvio, 4), avisos, Metodo);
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
