using System.Globalization;

namespace CadeLabs.Application.Extensions;

/// <summary>
/// Formatação determinística para textos explicativos ("500 000", "806,40", "4,2%"),
/// independente da cultura do servidor.
/// </summary>
public static class FormatacaoExtensions
{
    private static readonly NumberFormatInfo Formato = new()
    {
        NumberGroupSeparator = " ",
        NumberDecimalSeparator = ",",
        NumberGroupSizes = [3]
    };

    public static string ToValor(this decimal valor) =>
        valor == decimal.Truncate(valor)
            ? valor.ToString("#,##0", Formato)
            : valor.ToString("#,##0.00", Formato);

    public static string ToPercentagem(this decimal fraccao) =>
        (fraccao * 100m).ToString("0.##", Formato) + "%";

    public static string ToMm(this decimal milimetros) =>
        milimetros.ToString("0.#", Formato) + " mm";

    public static string ToData(this DateOnly data) =>
        data.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
}
