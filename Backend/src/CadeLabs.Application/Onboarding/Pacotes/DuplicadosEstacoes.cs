using CadeLabs.Application.Calculators;
using CadeLabs.Application.Configuracao;

namespace CadeLabs.Application.Onboarding.Pacotes;

public record SerieParaComparar(string Chave, string Nome, double Latitude, double Longitude, IReadOnlyDictionary<DateOnly, decimal?> Serie);

/// <param name="DiasComparados">Dias com valor nas duas séries em que pelo menos uma tem chuva (os dias secos dos dois não contam).</param>
public record SuspeitaDuplicado(string A, string NomeA, string B, string NomeB, double DistanciaKm, int DiasComparados,
    decimal PercentagemIguais, double? Correlacao, string Motivo);

/// <summary>
/// Possíveis duplicados entre estações (função pura): coordenadas muito próximas ou séries quase idênticas.
/// Só sinaliza para revisão: nunca funde estações.
/// </summary>
public static class DuplicadosEstacoes
{
    public static IReadOnlyList<SuspeitaDuplicado> Procurar(IReadOnlyList<SerieParaComparar> series, OpcoesPacotes o)
    {
        var r = new List<SuspeitaDuplicado>();
        for (var i = 0; i < series.Count; i++)
        for (var j = i + 1; j < series.Count; j++)
        {
            var (a, b) = (series[i], series[j]);
            var km = Math.Round(DistanciaCalculator.Km(a.Latitude, a.Longitude, b.Latitude, b.Longitude), 2);
            var pares = new List<(decimal A, decimal B)>();
            foreach (var (dia, va) in a.Serie)
                if (va is { } x && b.Serie.TryGetValue(dia, out var vb) && vb is { } y && (x > 0m || y > 0m))
                    pares.Add((x, y));
            var iguais = pares.Count == 0 ? 0m : Math.Round(100m * pares.Count(p => p.A == p.B) / pares.Count, 1);
            var correlacao = Pearson(pares);

            var motivos = new List<string>();
            if (km <= o.DistanciaDuplicadoKm) motivos.Add($"a {km} km (limite {o.DistanciaDuplicadoKm} km)");
            if (pares.Count >= o.MinimoDiasComunsDuplicado)
            {
                if (iguais >= o.PercentagemIguaisDuplicado) motivos.Add($"{iguais}% de dias iguais (limite {o.PercentagemIguaisDuplicado}%)");
                if (correlacao >= o.CorrelacaoDuplicado) motivos.Add($"correlação {correlacao:0.000} (limite {o.CorrelacaoDuplicado})");
            }
            if (motivos.Count > 0)
                r.Add(new SuspeitaDuplicado(a.Chave, a.Nome, b.Chave, b.Nome, km, pares.Count, iguais, correlacao, string.Join("; ", motivos)));
        }
        return r;
    }

    /// <summary>Correlação de Pearson (estatística descritiva; os mm não são alterados). Nula com menos de 3 pares ou variância zero.</summary>
    public static double? Pearson(IReadOnlyList<(decimal A, decimal B)> pares)
    {
        if (pares.Count < 3) return null;
        double ma = pares.Average(p => (double)p.A), mb = pares.Average(p => (double)p.B);
        double sab = 0, saa = 0, sbb = 0;
        foreach (var (a, b) in pares)
        {
            var (da, db) = ((double)a - ma, (double)b - mb);
            sab += da * db;
            saa += da * da;
            sbb += db * db;
        }
        return saa == 0 || sbb == 0 ? null : Math.Round(sab / Math.Sqrt(saa * sbb), 4);
    }
}
