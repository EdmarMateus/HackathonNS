using CadeLabs.Application.Configuracao;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Seguranca;

/// <summary>
/// Regras da palavra-passe: comprimento mínimo por perfil (Cliente 6, contas internas 10, configuráveis), diferente do
/// email e fora da lista de palavras comuns.
/// </summary>
public static class PoliticaPalavraPasse
{
    public const int MaxCaracteres = 128;

    /// <summary>Lista de erros (vazia = válida). O email já vem normalizado.</summary>
    public static IReadOnlyList<string> Validar(string? palavraPasse, string email, PerfilUtilizador perfil, OpcoesContas opcoes)
    {
        var erros = new List<string>();
        var p = palavraPasse ?? string.Empty;
        var minimo = Minimo(perfil, opcoes);
        if (p.Length < minimo)
            erros.Add($"A palavra-passe tem de ter pelo menos {minimo} caracteres.");
        if (p.Length > MaxCaracteres)
            erros.Add($"A palavra-passe pode ter no máximo {MaxCaracteres} caracteres.");
        var minusculas = p.Trim().ToLowerInvariant();
        var localEmail = email.Split('@')[0];
        if (minusculas == email || (localEmail.Length > 0 && minusculas == localEmail))
            erros.Add("A palavra-passe não pode ser igual ao email.");
        var letras = new string(minusculas.Where(char.IsLetter).ToArray());
        if (letras.Length > 0 && opcoes.PalavrasProibidas.Any(w => string.Equals(w, letras, StringComparison.OrdinalIgnoreCase)))
            erros.Add("Essa palavra-passe é muito comum. Escolha outra.");
        return erros;
    }

    /// <summary>Cliente: MinimoCaracteresCliente; Gestor, Operador e Inspector: MinimoCaracteresInterno.</summary>
    public static int Minimo(PerfilUtilizador perfil, OpcoesContas opcoes) =>
        Math.Max(1, perfil == PerfilUtilizador.Cliente ? opcoes.MinimoCaracteresCliente : opcoes.MinimoCaracteresInterno);

    public static string NormalizarEmail(string? email) => (email ?? string.Empty).Trim().ToLowerInvariant();

    /// <summary>Para logs: "a***@dominio.ao" (nunca o email completo).</summary>
    public static string MascararEmail(string email)
    {
        var i = email.IndexOf('@');
        return i <= 0 ? "***" : $"{email[0]}***{email[i..]}";
    }
}
