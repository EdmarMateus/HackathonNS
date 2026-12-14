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
        milimetros.ToString("#,##0.#", Formato) + " mm";

    /// <summary>1 mm de chuva = 1 litro por metro quadrado; mesmo formato que <see cref="ToMm"/>.</summary>
    public static string ToLitros(this decimal milimetros) =>
        milimetros.ToString("#,##0.#", Formato);

    /// <summary>Fracção com 2 casas ("0,77").</summary>
    public static string ToFraccao(this decimal valor) =>
        valor.ToString("0.00", Formato);

    /// <summary>Área até 4 casas ("2,5", "0,0234").</summary>
    public static string ToArea(this decimal valor) =>
        valor.ToString("#,##0.####", Formato);

    public static string ToData(this DateOnly data) =>
        data.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
}
