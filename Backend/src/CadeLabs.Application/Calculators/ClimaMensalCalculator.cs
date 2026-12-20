namespace CadeLabs.Application.Calculators;

/// <summary>Início típico das chuvas, em dias depois de 1 de Outubro (0 = esse dia).</summary>
public record InicioChuvas(decimal MediaDias, decimal DesvioDias, int Anos);

/// <summary>Chuva de cada mês (P50) e início típico das chuvas. Só informa quem semeia: não entra no prémio nem na indemnização. Funções puras.</summary>
public static class ClimaMensalCalculator
{
    /// <summary>Primeiro dia depois de 1 de Outubro com este total em três dias seguidos.</summary>
    public const decimal LimiarMm = 20m;
    private const int Janela = 3, UltimoMes = 6;

    /// <summary>Mediana do total do mês nos anos com dados; nula se nenhum ano servir.</summary>
    public static (decimal? Mm, int Anos) P50(Func<int, int, decimal?> totalDoMes, int mes, int anoInicio, int anoFim)
    {
        var v = Enumerable.Range(anoInicio, anoFim - anoInicio + 1).Select(a => totalDoMes(a, mes)).Where(x => x is not null).Select(x => x!.Value).Order().ToList();
        return v.Count == 0 ? (null, 0) : ((v[(v.Count - 1) / 2] + v[v.Count / 2]) / 2m, v.Count);
    }

    /// <summary>Total do mês de leituras diárias. Com mais de <paramref name="faltasMaxPct"/> % dos dias em falta é nulo; abaixo disso é proporcional aos dias com valor.</summary>
    public static decimal? TotalDoMes(IReadOnlyDictionary<DateOnly, decimal> validas, int ano, int mes, decimal faltasMaxPct)
    {
        var dias = DateTime.DaysInMonth(ano, mes);
        var comValor = Enumerable.Range(1, dias).Select(d => new DateOnly(ano, mes, d)).Where(validas.ContainsKey).Select(d => validas[d]).ToList();
        return comValor.Count == 0 || (dias - comValor.Count) * 100m > faltasMaxPct * dias ? null : comValor.Sum() * dias / comValor.Count;
    }

    /// <summary>
    /// O dia em que três dias seguidos, todos a partir de 1 de Outubro, somam pelo menos 20 mm. Nulo se não acontecer até Junho ou se até lá
    /// faltarem demasiados dias: o início verdadeiro podia estar num deles.
    /// </summary>
    public static DateOnly? Inicio(IReadOnlyDictionary<DateOnly, decimal> validas, int ano, decimal faltasMaxPct)
    {
        var primeiro = new DateOnly(ano, 10, 1);
        var falta = 0;
        for (var d = primeiro; d <= new DateOnly(ano + 1, UltimoMes, 30); d = d.AddDays(1))
        {
            if (!validas.ContainsKey(d)) falta++;
            var soma = Enumerable.Range(0, Janela).Select(i => d.AddDays(-i)).Where(x => x >= primeiro).Sum(x => validas.GetValueOrDefault(x));
            if (soma >= LimiarMm) return falta * 100m > faltasMaxPct * (d.DayNumber - primeiro.DayNumber + 1) ? null : d;
        }
        return null;
    }

    /// <summary>Média e desvio-padrão (populacional, como em A.2) do início; nulo com menos de <paramref name="anosMin"/> anos.</summary>
    public static InicioChuvas? InicioTipico(IReadOnlyDictionary<DateOnly, decimal> validas, int anoInicio, int anoFim, int anosMin, decimal faltasMaxPct)
    {
        var dias = Enumerable.Range(anoInicio, anoFim - anoInicio + 1).Select(a => (Ano: a, Dia: Inicio(validas, a, faltasMaxPct))).Where(x => x.Dia is not null)
            .Select(x => (decimal)(x.Dia!.Value.DayNumber - new DateOnly(x.Ano, 10, 1).DayNumber)).ToList();
        if (dias.Count < Math.Max(1, anosMin)) return null;
        var (media, desvio) = RiscoCalculator.MediaEDesvio(dias);
        return new(media, desvio, dias.Count);
    }
}
