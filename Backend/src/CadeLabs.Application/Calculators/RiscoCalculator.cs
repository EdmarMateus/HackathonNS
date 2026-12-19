using CadeLabs.Domain.Regras;

namespace CadeLabs.Application.Calculators;

/// <summary>Chuva de um dia de uma estação; nulo = em falta (nunca zero).</summary>
public readonly record struct ChuvaDia(DateOnly Data, decimal? Mm);

/// <summary>Chuva acumulada no período de cobertura de um ano (o ano em que o período começa).</summary>
/// <param name="Mm">Nulo quando o ano não tem dados que cheguem: não entra no cálculo.</param>
public record AcumuladoAno(int Ano, decimal? Mm, int DiasPeriodo, int DiasEmFalta, bool ComSatelite);

/// <summary>Um ano da simulação histórica: quanto choveu, o índice e a fracção do capital que a apólice teria pago.</summary>
public record AnoRisco(int Ano, decimal Mm, decimal IndicePct, string? Nivel, decimal Taxa, bool ComSatelite);

/// <summary>Indicadores de A.2. PE, σ e frequência são fracções (0,0417 = 4,17 %).</summary>
public record IndicadoresRisco(decimal NormalMm, IReadOnlyDictionary<string, decimal> PercentisMm, decimal PerdaEsperada, decimal DesvioPadrao,
    decimal Frequencia, int AnosComPagamento, int AnosTotal, AnoRisco PiorAno, IReadOnlyList<AnoRisco> Anos);

/// <summary>
/// Simulação histórica (burning cost) do Anexo A.2: aplica a tabela de A.5 a cada ano da série. Funções puras, sem relógio nem base de dados.
/// </summary>
public static class RiscoCalculator
{
    private static readonly int[] Percentis = [5, 10, 25, 50, 75, 90, 95];

    /// <summary>
    /// Acumulado do período em cada ano, de leituras diárias. Um ano com mais de <paramref name="faltasMaxPct"/> % de dias em falta fica nulo;
    /// abaixo disso o acumulado é proporcional aos dias com valor. Com <paramref name="mensalSatelite"/>, os dias em falta são preenchidos
    /// com a média diária do mês do CHIRPS × <paramref name="factorCalibracao"/> (A.2 passo 5).
    /// </summary>
    public static IReadOnlyList<AcumuladoAno> Acumular(IReadOnlyDictionary<DateOnly, decimal> validas, PeriodoCobertura periodo, int anoInicio, int anoFim,
        decimal faltasMaxPct, Func<int, int, decimal?>? mensalSatelite = null, decimal factorCalibracao = 1m)
    {
        var r = new List<AcumuladoAno>();
        foreach (var ano in Anos(periodo, anoInicio, anoFim))
        {
            var (ini, fim) = periodo.Datas(ano);
            int dias = 0, falta = 0, preenchidos = 0;
            decimal soma = 0m, satelite = 0m;
            for (var d = ini; d <= fim; d = d.AddDays(1))
            {
                dias++;
                if (validas.TryGetValue(d, out var mm)) { soma += mm; continue; }
                falta++;
                if (mensalSatelite?.Invoke(d.Year, d.Month) is { } mes)
                {
                    satelite += mes * factorCalibracao / DateTime.DaysInMonth(d.Year, d.Month);
                    preenchidos++;
                }
            }
            var porPreencher = falta - preenchidos;
            decimal? total = porPreencher * 100m > faltasMaxPct * dias || porPreencher == dias
                ? null
                : (soma + satelite) * dias / (dias - porPreencher);
            r.Add(new AcumuladoAno(ano, total, dias, falta, preenchidos > 0));
        }
        return r;
    }

    /// <summary>Acumulado do período em cada ano, de totais mensais: um mês partido conta em proporção dos dias.</summary>
    public static IReadOnlyList<AcumuladoAno> AcumularMensal(Func<int, int, decimal?> mensal, PeriodoCobertura periodo, int anoInicio, int anoFim, decimal faltasMaxPct) =>
        Acumular(new Dictionary<DateOnly, decimal>(), periodo, anoInicio, anoFim, faltasMaxPct, mensal);

    /// <summary>Anos cujo período cabe inteiro na série (num período que atravessa o ano, o último começa um ano antes).</summary>
    public static IEnumerable<int> Anos(PeriodoCobertura periodo, int anoInicio, int anoFim) =>
        Enumerable.Range(anoInicio, Math.Max(0, anoFim - anoInicio + 1 - (periodo.AtravessaAno ? 1 : 0)));

    /// <summary>Estação ÷ satélite nos anos em que ambos têm valor; 1 com menos de 10 anos comuns.</summary>
    public static decimal FactorCalibracao(IReadOnlyList<AcumuladoAno> estacao, IReadOnlyList<AcumuladoAno> satelite)
    {
        var pares = estacao.Join(satelite, e => e.Ano, s => s.Ano, (e, s) => (e, s)).Where(x => x.e.Mm is not null && x.s.Mm is not null).ToList();
        var somaSat = pares.Sum(x => x.s.Mm!.Value);
        return pares.Count < 10 || somaSat <= 0 ? 1m : pares.Sum(x => x.e.Mm!.Value) / somaSat;
    }

    /// <summary>Normal (média de <paramref name="normalInicio"/> a <paramref name="normalFim"/>), r(ano), PE, σ (populacional), frequência e pior ano. Nulo sem anos.</summary>
    public static IndicadoresRisco? Calcular(IReadOnlyList<AcumuladoAno> serie, TabelaIndice tabela, int normalInicio, int normalFim)
    {
        var validos = serie.Where(a => a.Mm is not null).OrderBy(a => a.Ano).ToList();
        var daNormal = validos.Where(a => a.Ano >= normalInicio && a.Ano <= normalFim).Select(a => a.Mm!.Value).ToList();
        if (daNormal.Count == 0 || daNormal.Average() <= 0) return null;
        var normal = daNormal.Average();

        var anos = validos.Select(a =>
        {
            var indice = TabelaIndice.Indice(a.Mm!.Value, normal);
            var nivel = tabela.Avaliar(indice);
            return new AnoRisco(a.Ano, Arredondamento.Mm(a.Mm.Value), Arredondamento.Mm(indice), nivel?.Nome, tabela.Taxa(indice), a.ComSatelite);
        }).ToList();
        var (pe, sigma) = MediaEDesvio(anos.Select(a => a.Taxa).ToList());
        var comPagamento = anos.Count(a => a.Taxa > 0);
        var ordenados = daNormal.Order().ToList();
        return new IndicadoresRisco(normal, Percentis.ToDictionary(p => $"P{p}", p => Arredondamento.Mm(Percentil(ordenados, p))), pe, sigma,
            (decimal)comPagamento / anos.Count, comPagamento, anos.Count,
            anos.OrderByDescending(a => a.Taxa).ThenByDescending(a => Math.Abs(a.IndicePct - 100m)).First(), anos);
    }

    public static (decimal Media, decimal Desvio) MediaEDesvio(IReadOnlyList<decimal> taxas)
    {
        var media = taxas.Average();
        return (media, (decimal)Math.Sqrt((double)taxas.Average(t => (t - media) * (t - media))));
    }

    /// <summary>Diferença relativa de PE entre a fonte principal e a de confirmação, em %, só nos anos que as duas têm (A.2 passo 6).</summary>
    public static decimal DiferencaPct(IndicadoresRisco principal, IndicadoresRisco confirmacao)
    {
        var pares = principal.Anos.Join(confirmacao.Anos, a => a.Ano, b => b.Ano, (a, b) => (A: a.Taxa, B: b.Taxa)).ToList();
        if (pares.Count == 0) return 100m;
        decimal a = pares.Average(x => x.A), b = pares.Average(x => x.B);
        return a == b ? 0m : a == 0m ? 100m : Math.Abs(a - b) / a * 100m;
    }

    private static decimal Percentil(IReadOnlyList<decimal> ordenados, int p)
    {
        var pos = p / 100m * (ordenados.Count - 1);
        var i = (int)pos;
        return i + 1 >= ordenados.Count ? ordenados[^1] : ordenados[i] + (pos - i) * (ordenados[i + 1] - ordenados[i]);
    }
}
