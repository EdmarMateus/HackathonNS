using System.Globalization;
using System.Text;

namespace CadeLabs.Application.Extensions;

/// <summary>Nome normalizado de uma estação ou município: maiúsculas, sem acentos, só letras, dígitos e "_".</summary>
public static class NomeEstacao
{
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
}
