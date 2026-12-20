namespace CadeLabs.Application.Calculators;

/// <summary>Chuva esperada no ciclo, comparada com a água de que a cultura precisa.</summary>
public enum SituacaoAgua
{
    [System.ComponentModel.Description("Falta chuva")] Abaixo = 1,
    [System.ComponentModel.Description("Um pouco abaixo")] PoucoAbaixo = 2,
    [System.ComponentModel.Description("Dentro do que precisa")] Dentro = 3,
    [System.ComponentModel.Description("Um pouco acima")] PoucoAcima = 4,
    [System.ComponentModel.Description("Chuva a mais")] Acima = 5
}

/// <summary>Uma fase da cultura: duração e coeficiente cultural (FAO-56).</summary>
public record FaseAgua(int Dias, decimal Kc);

/// <summary>Água de que a cultura precisa no ciclo inteiro (não por mês). <paramref name="ToleranciaPct"/>: até onde o desvio conta como pequeno.</summary>
public record NecessidadeAgua(decimal MinMm, decimal MaxMm, decimal ToleranciaPct, IReadOnlyList<FaseAgua> Fases)
{
    public int CicloDias => Fases.Sum(f => f.Dias);
}

/// <param name="ATempo">Em cada fase, a chuva somada desde a sementeira já chega para o que a cultura gastou até aí.</param>
public record ChuvaNoCiclo(DateOnly Sementeira, DateOnly Colheita, decimal TotalMm, SituacaoAgua Situacao, bool ATempo, int AnosAbaixo, int AnosAcima, int Anos)
{
    /// <summary>Boa data pela chuva: a média cabe no intervalo, chega a tempo e falta em não mais de 1 ano em cada 5.</summary>
    public bool Fiavel => Situacao == SituacaoAgua.Dentro && ATempo && AnosAbaixo * 5 <= Anos;
}

/// <summary>
/// Soma a chuva da sementeira à colheita em cada ano passado e compara-a com a necessidade da cultura. Só informa quem semeia: não entra
/// no prémio nem na indemnização. Funções puras.
/// </summary>
public static class AguaCulturaCalculator
{
    public static SituacaoAgua Situar(decimal mm, NecessidadeAgua n)
    {
        var folga = n.ToleranciaPct / 100m;
        return mm < n.MinMm * (1 - folga) ? SituacaoAgua.Abaixo : mm < n.MinMm ? SituacaoAgua.PoucoAbaixo
            : mm <= n.MaxMm ? SituacaoAgua.Dentro : mm <= n.MaxMm * (1 + folga) ? SituacaoAgua.PoucoAcima : SituacaoAgua.Acima;
    }

    /// <summary>Datas de sementeira que se comparam: dia 1 e 15 de cada mês, de Setembro a Fevereiro.</summary>
    public static IEnumerable<DateOnly> Datas(int ano) =>
        Enumerable.Range(0, 6).Select(i => new DateOnly(ano, 9, 1).AddMonths(i)).SelectMany(d => new[] { d, d.AddDays(14) });

    /// <summary>
    /// Chuva média no ciclo de quem semeia neste dia. <paramref name="totalDoMes"/> dá o total de um mês de um ano (um mês partido conta em
    /// proporção dos dias); um ano com um mês sem dados não conta. Nulo com menos de <paramref name="anosMin"/> anos.
    /// </summary>
    public static ChuvaNoCiclo? Avaliar(Func<int, int, decimal?> totalDoMes, DateOnly sementeira, NecessidadeAgua n, int anoInicio, int anoFim, int anosMin)
    {
        // O ano da campanha é aquele em que começam as chuvas: Janeiro e Fevereiro já são do ano seguinte.
        var depois = sementeira.Month < 9 ? 1 : 0;
        // Soma da chuva desde a sementeira até ao fim de cada fase, por ano.
        var anos = Enumerable.Range(anoInicio, anoFim - anoInicio + 1).Select(a => Acumulado(totalDoMes, sementeira, a + depois, n.Fases)).Where(x => x is not null).Select(x => x!).ToList();
        if (anos.Count < Math.Max(1, anosMin)) return null;

        var gasto = n.Fases.Sum(f => f.Dias * f.Kc);
        decimal peso = 0m;
        var aTempo = true;
        for (var i = 0; i < n.Fases.Count; i++)
        {
            peso += n.Fases[i].Dias * n.Fases[i].Kc;
            aTempo &= anos.Average(a => a[i]) >= n.MinMm * (1 - n.ToleranciaPct / 100m) * peso / gasto;
        }
        var media = anos.Average(a => a[^1]);
        return new(sementeira, sementeira.AddDays(n.CicloDias - 1), media, Situar(media, n), aTempo,
            anos.Count(a => a[^1] < n.MinMm), anos.Count(a => a[^1] > n.MaxMm), anos.Count);
    }

    private static IReadOnlyList<decimal>? Acumulado(Func<int, int, decimal?> totalDoMes, DateOnly sementeira, int ano, IReadOnlyList<FaseAgua> fases)
    {
        var d = new DateOnly(ano, sementeira.Month, sementeira.Day);
        var soma = 0m;
        var r = new List<decimal>();
        foreach (var f in fases)
        {
            var fim = d.AddDays(f.Dias);
            while (d < fim)
            {
                var inicio = d;
                var mesSeguinte = new DateOnly(d.Year, d.Month, 1).AddMonths(1);
                d = mesSeguinte < fim ? mesSeguinte : fim;
                if (totalDoMes(inicio.Year, inicio.Month) is not { } mm) return null;
                soma += mm * (d.DayNumber - inicio.DayNumber) / DateTime.DaysInMonth(inicio.Year, inicio.Month);
            }
            r.Add(soma);
        }
        return r;
    }
}
