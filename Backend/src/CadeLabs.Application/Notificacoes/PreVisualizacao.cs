using System.Text.RegularExpressions;

namespace CadeLabs.Application.Notificacoes;

/// <summary>
/// Pré-visualização de uma notificação (ecrã bloqueado, lista): título e primeira frase, sem montantes — quem estiver ao lado
/// não deve ver quanto o agricultor pagou ou recebe. O valor só aparece dentro da app.
/// </summary>
public static partial class PreVisualizacao
{
    public const int MaximoCaracteres = 120;

    [GeneratedRegex(@"\d[\d\s.,]*\s*(AOA|Kz|kwanzas?)", RegexOptions.IgnoreCase)]
    private static partial Regex Montante();

    public static string De(string titulo, string mensagem)
    {
        var primeira = mensagem.Split(". ", 2)[0].TrimEnd('.');
        var texto = Montante().Replace($"{titulo}: {primeira}.", "(valor na app)");
        return texto.Length <= MaximoCaracteres ? texto : texto[..(MaximoCaracteres - 1)] + "…";
    }
}
