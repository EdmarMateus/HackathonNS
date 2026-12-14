using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Regras;

/// <summary>Classifica o período de uma observação. Função pura.</summary>
public static class PeriodoObservacao
{
    private static readonly int[] IniciosPentada = [1, 6, 11, 16, 21, 26];

    /// <summary>
    /// Diária se início = fim. Pêntada se for uma das seis do mês (1–5, 6–10, 11–15, 16–20, 21–25, 26–fim).
    /// Qualquer outro período: nulo (inválido).
    /// </summary>
    public static Granularidade? Classificar(DateOnly inicio, DateOnly fim)
    {
        if (fim == inicio) return Granularidade.Diaria;
        if (fim < inicio || fim.Month != inicio.Month || fim.Year != inicio.Year) return null;
        if (!IniciosPentada.Contains(inicio.Day)) return null;
        var fimEsperado = inicio.Day == 26
            ? new DateOnly(inicio.Year, inicio.Month, DateTime.DaysInMonth(inicio.Year, inicio.Month))
            : inicio.AddDays(4);
        return fim == fimEsperado ? Granularidade.Pentada : null;
    }

    public static int Dias(DateOnly inicio, DateOnly fim) => fim.DayNumber - inicio.DayNumber + 1;
}
