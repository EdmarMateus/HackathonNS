using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Regras;

/// <summary>Classifica o período de uma observação. Função pura.</summary>
public static class PeriodoObservacao
{
    private static readonly int[] IniciosPentada = [1, 6, 11, 16, 21, 26];
    private static readonly int[] IniciosDecada = [1, 11, 21];

    /// <summary>
    /// Diária se início = fim. Pêntada se for uma das seis do mês (1–5, 6–10, 11–15, 16–20, 21–25, 26–fim).
    /// Década se for uma das três do mês (1–10, 11–20, 21–fim). Fim incluído. Qualquer outro período: nulo (inválido).
    /// </summary>
    public static Granularidade? Classificar(DateOnly inicio, DateOnly fim)
    {
        if (fim == inicio) return Granularidade.Diaria;
        if (fim < inicio || fim.Month != inicio.Month || fim.Year != inicio.Year) return null;
        var ultimo = DateTime.DaysInMonth(inicio.Year, inicio.Month);
        if (IniciosPentada.Contains(inicio.Day) && fim.Day == (inicio.Day == 26 ? ultimo : inicio.Day + 4))
            return Granularidade.Pentada;
        if (IniciosDecada.Contains(inicio.Day) && fim.Day == (inicio.Day == 21 ? ultimo : inicio.Day + 9))
            return Granularidade.Decada;
        return null;
    }

    /// <summary>Pêntada (início e fim incluído) que contém a data.</summary>
    public static (DateOnly Inicio, DateOnly Fim) Pentada(DateOnly data)
    {
        var n = Math.Min((data.Day - 1) / 5, 5);
        var inicio = new DateOnly(data.Year, data.Month, n * 5 + 1);
        var fim = n == 5 ? new DateOnly(data.Year, data.Month, DateTime.DaysInMonth(data.Year, data.Month)) : inicio.AddDays(4);
        return (inicio, fim);
    }

    public static int Dias(DateOnly inicio, DateOnly fim) => fim.DayNumber - inicio.DayNumber + 1;
}
