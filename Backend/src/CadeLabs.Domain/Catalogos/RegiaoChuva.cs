namespace CadeLabs.Domain.Catalogos;

/// <summary>Dia e mês (sem ano): as épocas chuvosas atravessam o ano civil.</summary>
public readonly record struct DiaMes(int Mes, int Dia)
{
    public DateOnly NoAno(int ano) => new(ano, Mes, Math.Min(Dia, DateTime.DaysInMonth(ano, Mes)));
    public override string ToString() => $"{Dia:00}/{Mes:00}";
}

/// <summary>
/// Região de chuva do INAMET, com a janela da época chuvosa.
/// [A CONFIRMAR] a ligação linha ↔ região do quadro apresentado pelo INAMET (Sousa Afonso et al., 2025).
/// </summary>
public record RegiaoChuva(string Codigo, string Nome, DiaMes InicioEpoca, DiaMes FimEpoca)
{
    /// <summary>Época chuvosa que começa no ano <paramref name="anoInicio"/> (termina no ano seguinte).</summary>
    public (DateOnly Inicio, DateOnly Fim) Epoca(int anoInicio) => (InicioEpoca.NoAno(anoInicio), FimEpoca.NoAno(anoInicio + 1));

    /// <summary>A data está dentro de uma época chuvosa, alargada <paramref name="toleranciaDias"/> para cada lado?</summary>
    public bool DentroDaEpoca(DateOnly data, int toleranciaDias)
    {
        foreach (var ano in new[] { data.Year - 1, data.Year })
        {
            var (i, f) = Epoca(ano);
            if (data >= i.AddDays(-toleranciaDias) && data <= f.AddDays(toleranciaDias))
                return true;
        }
        return false;
    }

    /// <summary>Época mais próxima da data (a que contém a data, ou a próxima a começar).</summary>
    public (DateOnly Inicio, DateOnly Fim) EpocaMaisProxima(DateOnly data)
    {
        // A época que contém a data ou, depois do fim dela, a próxima (é a informação útil: quando volta a poder semear).
        var anterior = Epoca(data.Year - 1);
        if (data <= anterior.Fim) return anterior;
        return Epoca(data.Year);
    }
}

public static class CatalogoRegioes
{
    public const string Versao = "INAMET-2025-7R (a confirmar)";

    /// <summary>Ordem do quadro do slide do INAMET.</summary>
    public static readonly IReadOnlyList<RegiaoChuva> Todas =
    [
        new("R1", "Noroeste", new(9, 8), new(5, 31)),
        new("R2", "Nordeste", new(8, 1), new(6, 3)),
        new("R3", "Centro-Oeste", new(9, 9), new(5, 18)),
        new("R4", "Centro-Leste", new(8, 29), new(5, 16)),
        new("R5", "Sudoeste", new(10, 7), new(5, 9)),
        new("R6", "Centro-Sul", new(9, 16), new(5, 13)),
        new("R7", "Sudeste", new(9, 20), new(5, 12))
    ];

    public static RegiaoChuva? Obter(string? codigo) =>
        string.IsNullOrWhiteSpace(codigo) ? null : Todas.FirstOrDefault(r => r.Codigo.Equals(codigo.Trim(), StringComparison.OrdinalIgnoreCase));
}
