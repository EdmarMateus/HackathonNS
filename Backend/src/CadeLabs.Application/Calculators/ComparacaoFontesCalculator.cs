namespace CadeLabs.Application.Calculators;

/// <param name="Diferenca">A − B, em mm, quando as duas fontes têm valor.</param>
public record LinhaComparacao(string LocalCodigo, DateOnly Inicio, DateOnly Fim, decimal? MilimetrosA, decimal? MilimetrosB, decimal? Diferenca);

/// <param name="ViesMedio">Média de A − B nas pêntadas com as duas fontes, em mm (1 casa, metade para cima). Nulo sem pares.</param>
/// <param name="Correlacao">Correlação de Pearson entre A e B nos mesmos pares (4 casas). Nula com menos de 3 pares ou variância zero.</param>
/// <param name="PentadasEmFalta">Pêntadas (local × pêntada) em que pelo menos uma das fontes não tem valor.</param>
/// <param name="EamMm">Erro absoluto médio: média de |A − B| nos pares, em mm (1 casa). Nulo sem pares.</param>
/// <param name="RmseMm">Raiz da média de (A − B)², em mm (1 casa). Nulo sem pares.</param>
/// <param name="CompletudePct">Pares com as duas fontes ÷ todas as pêntadas (local × pêntada), em % (2 casas).</param>
public record ResumoComparacao(int Pentadas, int PentadasComparadas, int PentadasEmFalta, decimal? ViesMedio, double? Correlacao,
    decimal? EamMm = null, decimal? RmseMm = null, decimal CompletudePct = 0);

/// <summary>
/// Compara duas fontes pêntada a pêntada, nos mesmos locais. Função pura. Mede o erro dos dados entre fontes
/// (não o risco de base nem o erro de cálculo).
/// </summary>
public static class ComparacaoFontesCalculator
{
    public const int MinimoParesCorrelacao = 3;

    public const string Metodo =
        "Por local e pêntada: A − B quando as duas fontes têm valor. Viés médio = média de A − B. " +
        "EAM = média de |A − B|; RMSE = raiz da média de (A − B)². Completude = pares ÷ (locais × pêntadas). " +
        "Correlação de Pearson sobre os mesmos pares. Valores diários somados por pêntada só quando existem todos os dias.";

    /// <param name="valoresA">Por local: valores da fonte A por início de pêntada.</param>
    public static (IReadOnlyList<LinhaComparacao> Linhas, ResumoComparacao Resumo) Comparar(
        IReadOnlyList<string> locais,
        IReadOnlyList<(DateOnly Inicio, DateOnly Fim)> pentadas,
        IReadOnlyDictionary<string, IReadOnlyDictionary<DateOnly, ValorPentada>> valoresA,
        IReadOnlyDictionary<string, IReadOnlyDictionary<DateOnly, ValorPentada>> valoresB)
    {
        var linhas = new List<LinhaComparacao>();
        foreach (var local in locais)
        foreach (var (inicio, fim) in pentadas)
        {
            var a = valoresA.GetValueOrDefault(local)?.GetValueOrDefault(inicio)?.Milimetros;
            var b = valoresB.GetValueOrDefault(local)?.GetValueOrDefault(inicio)?.Milimetros;
            linhas.Add(new LinhaComparacao(local, inicio, fim, a, b, a is { } x && b is { } y ? x - y : null));
        }

        var pares = linhas.Where(l => l.Diferenca is not null).ToList();
        decimal? vies = pares.Count == 0 ? null : Arredondamento.Mm(pares.Average(l => l.Diferenca!.Value));
        decimal? eam = pares.Count == 0 ? null : Arredondamento.Mm(pares.Average(l => Math.Abs(l.Diferenca!.Value)));
        // A raiz quadrada não existe em decimal: calcula-se em double e arredonda-se a 1 casa no fim.
        decimal? rmse = pares.Count == 0 ? null
            : Arredondamento.Mm((decimal)Math.Sqrt((double)pares.Average(l => l.Diferenca!.Value * l.Diferenca!.Value)));
        var completude = linhas.Count == 0 ? 0m : Math.Round(100m * pares.Count / linhas.Count, 2, MidpointRounding.AwayFromZero);
        return (linhas, new ResumoComparacao(linhas.Count, pares.Count, linhas.Count - pares.Count, vies,
            Correlacao(pares.Select(l => (l.MilimetrosA!.Value, l.MilimetrosB!.Value)).ToList()), eam, rmse, completude));
    }

    /// <summary>Pearson. A correlação não tem unidade: calcula-se em double e arredonda-se a 4 casas no fim.</summary>
    public static double? Correlacao(IReadOnlyList<(decimal A, decimal B)> pares)
    {
        if (pares.Count < MinimoParesCorrelacao) return null;
        var xs = pares.Select(p => (double)p.A).ToArray();
        var ys = pares.Select(p => (double)p.B).ToArray();
        double mx = xs.Average(), my = ys.Average();
        double sxy = 0, sxx = 0, syy = 0;
        for (var i = 0; i < xs.Length; i++)
        {
            sxy += (xs[i] - mx) * (ys[i] - my);
            sxx += (xs[i] - mx) * (xs[i] - mx);
            syy += (ys[i] - my) * (ys[i] - my);
        }
        return sxx == 0 || syy == 0 ? null : Arredondamento.Estatistica(sxy / Math.Sqrt(sxx * syy));
    }
}
