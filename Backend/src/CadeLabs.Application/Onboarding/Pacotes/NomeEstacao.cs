using System.Globalization;
using System.Text;

namespace CadeLabs.Application.Onboarding.Pacotes;

/// <summary>Nome de estação normalizado (maiúsculas, sem acentos, só letras, dígitos e "_") e o código do local que dele resulta.</summary>
public static class NomeEstacao
{
    public const int MaxCodigo = 80;

    public static string Normalizar(string nome)
    {
        var sb = new StringBuilder();
        foreach (var c in nome.Trim().Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            if (char.IsLetterOrDigit(c)) sb.Append(char.ToUpperInvariant(c));
            else if (sb.Length > 0 && sb[^1] != '_') sb.Append('_');
        }
        return sb.ToString().Trim('_');
    }

    /// <summary>"{fonte}:{nome normalizado}", cortado a 80 caracteres. A fonte vem dos dados (FonteDados.Codigo).</summary>
    public static string Codigo(string codigoFonte, string nomeNormalizado)
    {
        var c = $"{codigoFonte}:{nomeNormalizado}";
        return c.Length <= MaxCodigo ? c : c[..MaxCodigo];
    }
}
