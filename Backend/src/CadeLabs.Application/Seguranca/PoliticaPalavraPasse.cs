using CadeLabs.Application.Configuracao;

namespace CadeLabs.Application.Seguranca;

/// <summary>Regras da palavra-passe: comprimento mínimo, diferente do email e fora da lista de palavras proibidas.</summary>
public static class PoliticaPalavraPasse
{
    public const int MaxCaracteres = 128;

    /// <summary>Lista de erros (vazia = válida). O email já vem normalizado.</summary>
    public static IReadOnlyList<string> Validar(string? palavraPasse, string email, OpcoesContas opcoes)
    {
        var erros = new List<string>();
        var p = palavraPasse ?? string.Empty;
        if (p.Length < opcoes.MinimoCaracteresPalavraPasse)
            erros.Add($"A palavra-passe tem de ter pelo menos {opcoes.MinimoCaracteresPalavraPasse} caracteres.");
        if (p.Length > MaxCaracteres)
            erros.Add($"A palavra-passe tem no máximo {MaxCaracteres} caracteres.");
        var minusculas = p.Trim().ToLowerInvariant();
        var localEmail = email.Split('@')[0];
        if (minusculas == email || (localEmail.Length > 0 && minusculas == localEmail))
            erros.Add("A palavra-passe não pode ser igual ao email.");
        var letras = new string(minusculas.Where(char.IsLetter).ToArray());
        if (letras.Length > 0 && opcoes.PalavrasProibidas.Any(w => string.Equals(w, letras, StringComparison.OrdinalIgnoreCase)))
            erros.Add("A palavra-passe é demasiado comum.");
        return erros;
    }

    public static string NormalizarEmail(string? email) => (email ?? string.Empty).Trim().ToLowerInvariant();

    /// <summary>Para logs: "a***@dominio.ao" (nunca o email completo).</summary>
    public static string MascararEmail(string email)
    {
        var i = email.IndexOf('@');
        return i <= 0 ? "***" : $"{email[0]}***{email[i..]}";
    }
}
