using System.Globalization;
using System.Text;

namespace CadeLabs.Application.Uploads;

/// <summary>
/// Escrita de CSV para exportação, sem injecção de fórmulas: um texto que comece por =, +, -, @, tabulação ou CR
/// leva um apóstrofo à frente (o Excel/LibreOffice mostra-o como texto). Números (ex.: −14,9177) ficam como estão.
/// </summary>
public static class CsvSeguro
{
    private static readonly char[] Perigosos = ['=', '+', '-', '@', '\t', '\r'];

    public static string Celula(string? valor)
    {
        if (string.IsNullOrEmpty(valor)) return "";
        var v = valor;
        if (Perigosos.Contains(v[0]) && !decimal.TryParse(v, NumberStyles.Number, CultureInfo.InvariantCulture, out _))
            v = "'" + v;
        return v.IndexOfAny([',', '"', '\n', '\r']) >= 0 || v != v.Trim() ? $"\"{v.Replace("\"", "\"\"")}\"" : v;
    }

    public static string Linha(IEnumerable<string?> celulas) => string.Join(",", celulas.Select(Celula));

    public static string Numero(decimal? v) => v?.ToString(CultureInfo.InvariantCulture) ?? "";
    public static string Numero(double v) => v.ToString(CultureInfo.InvariantCulture);
}
