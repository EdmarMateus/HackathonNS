using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Catalogos;

/// <param name="Capital">Sede da província (ponto de referência).</param>
/// <param name="Latitude">Ponto de referência aproximado da capital (não é a posição de uma estação).</param>
/// <param name="ProvinciaAntiga">Província na divisão antiga de 18, para ler séries históricas do INAMET.</param>
/// <param name="RegiaoCodigo">Região de chuva por omissão [A CONFIRMAR]. Uma província pode cruzar regiões:
/// a elegibilidade usa a região da estação/célula escolhida.</param>
public record ProvinciaInfo(Provincia Provincia, string Nome, string Capital, double Latitude, double Longitude,
    string ProvinciaAntiga, string RegiaoCodigo);

/// <summary>
/// Catálogo versionado das 21 províncias (divisão político-administrativa de 2024), com o mapeamento para as 18 antigas.
/// Coordenadas: ponto de referência aproximado da capital, para centrar o mapa e para a precisão "aproximada"
/// quando a lavra não tem GPS. Não são coordenadas de estações.
/// </summary>
public static class CatalogoProvincias
{
    public const string Versao = "AO-2024-21";
    public const string VersaoAntiga = "AO-18";

    /// <summary>Províncias actualmente expostas nos seletores operacionais.</summary>
    public static readonly IReadOnlyList<Provincia> Suportadas =
        [Provincia.IcoloEBengo, Provincia.Huila, Provincia.CuanzaSul];

    public static bool Suportada(Provincia p) => Suportadas.Contains(p);

    public static readonly IReadOnlyList<ProvinciaInfo> Todas =
    [
        new(Provincia.Bengo, "Bengo", "Caxito", -8.578, 13.664, "Bengo", "R1"),
        new(Provincia.Benguela, "Benguela", "Benguela", -12.578, 13.407, "Benguela", "R3"),
        new(Provincia.Bie, "Bié", "Cuíto", -12.383, 16.933, "Bié", "R6"),
        new(Provincia.Cabinda, "Cabinda", "Cabinda", -5.550, 12.200, "Cabinda", "R1"),
        new(Provincia.Cuando, "Cuando", "Mavinga", -15.790, 20.360, "Cuando Cubango", "R7"),
        new(Provincia.CuanzaNorte, "Cuanza Norte", "N'dalatando", -9.298, 14.911, "Cuanza Norte", "R1"),
        new(Provincia.CuanzaSul, "Cuanza Sul", "Sumbe", -11.206, 13.844, "Cuanza Sul", "R3"),
        new(Provincia.Cubango, "Cubango", "Menongue", -14.659, 17.691, "Cuando Cubango", "R7"),
        new(Provincia.Cunene, "Cunene", "Ondjiva", -17.067, 15.733, "Cunene", "R5"),
        new(Provincia.Huambo, "Huambo", "Huambo", -12.776, 15.739, "Huambo", "R6"),
        new(Provincia.Huila, "Huíla", "Lubango", -14.917, 13.493, "Huíla", "R6"),
        new(Provincia.IcoloEBengo, "Icolo e Bengo", "Catete", -9.108, 13.700, "Luanda", "R1"),
        new(Provincia.Luanda, "Luanda", "Luanda", -8.839, 13.289, "Luanda", "R1"),
        new(Provincia.LundaNorte, "Lunda Norte", "Dundo", -7.380, 20.833, "Lunda Norte", "R2"),
        new(Provincia.LundaSul, "Lunda Sul", "Saurimo", -9.660, 20.392, "Lunda Sul", "R2"),
        new(Provincia.Malanje, "Malanje", "Malanje", -9.540, 16.341, "Malanje", "R2"),
        new(Provincia.Moxico, "Moxico", "Luena", -11.783, 19.917, "Moxico", "R4"),
        new(Provincia.MoxicoLeste, "Moxico Leste", "Cazombo", -11.886, 22.912, "Moxico", "R4"),
        new(Provincia.Namibe, "Namibe", "Moçâmedes", -15.196, 12.152, "Namibe", "R5"),
        new(Provincia.Uige, "Uíge", "Uíge", -7.609, 15.061, "Uíge", "R1"),
        new(Provincia.Zaire, "Zaire", "Mbanza Kongo", -6.267, 14.240, "Zaire", "R1")
    ];

    public static ProvinciaInfo Obter(Provincia p) => Todas.First(x => x.Provincia == p);

    /// <summary>Províncias novas que vêm de uma antiga (ex.: "Cuando Cubango" → Cuando, Cubango).</summary>
    public static IReadOnlyList<Provincia> DaAntiga(string provinciaAntiga) =>
        Todas.Where(x => x.ProvinciaAntiga.Equals(provinciaAntiga.Trim(), StringComparison.OrdinalIgnoreCase))
            .Select(x => x.Provincia).ToList();

    public static IReadOnlyList<string> Antigas => Todas.Select(x => x.ProvinciaAntiga).Distinct().OrderBy(x => x).ToList();

    public static RegiaoChuva Regiao(Provincia p) => CatalogoRegioes.Obter(Obter(p).RegiaoCodigo)!;

    /// <summary>Região R1–R7 da província como enum (o número da região). [A CONFIRMAR] com o INAMET.</summary>
    public static RegiaoClimatica RegiaoClimatica(Provincia p) => (RegiaoClimatica)int.Parse(Obter(p).RegiaoCodigo[1..]);

    /// <summary>Lê o nome de uma província: aceita o código ("CuanzaSul"), o nome ("Cuanza Sul") e sem acentos ("Huila").</summary>
    public static Provincia? Ler(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return null;
        var t = SemAcentos(texto.Trim()).Replace(" ", "").Replace("-", "").ToLowerInvariant();
        foreach (var p in Todas)
            if (SemAcentos(p.Nome).Replace(" ", "").ToLowerInvariant() == t || p.Provincia.ToString().ToLowerInvariant() == t)
                return p.Provincia;
        return null;
    }

    /// <summary>Caixa que contém Angola (com margem), para recusar coordenadas fora do país.</summary>
    public static bool DentroDeAngola(double lat, double lon) => lat is >= -18.1 and <= -4.3 && lon is >= 11.6 and <= 24.1;

    private static string SemAcentos(string s)
    {
        var normal = s.Normalize(System.Text.NormalizationForm.FormD);
        return new string(normal.Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark).ToArray());
    }
}
