using System.Globalization;
using System.Text;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Catalogos;

/// <summary>
/// Municípios/regiões suportados por província no MVP (alinhados aos datasets INAMET/GGPEN).
/// </summary>
public static class CatalogoMunicipios
{
    private static readonly IReadOnlyDictionary<Provincia, IReadOnlyList<string>> Mapa =
        new Dictionary<Provincia, IReadOnlyList<string>>
        {
            [Provincia.CuanzaSul] = ["Calulo", "Cela", "Gabela", "Mussende"],
            [Provincia.Huila] = ["Caconda", "Chipindo", "Dongo", "Libongue", "Mapunda", "Quipindo"],
            [Provincia.IcoloEBengo] = ["Quiminha", "Zango"]
        };

    public static IReadOnlyDictionary<Provincia, IReadOnlyList<string>> PorProvincia => Mapa;

    public static IReadOnlyList<string> De(Provincia provincia) =>
        Mapa.TryGetValue(provincia, out var lista) ? lista : [];

    /// <summary>
    /// Devolve o nome oficial do município/região se pertencer à província indicada (ignora acentos, caixa e espaços extra).
    /// </summary>
    public static string? NormalizarOuNull(Provincia provincia, string? municipio)
    {
        if (string.IsNullOrWhiteSpace(municipio) || !Mapa.TryGetValue(provincia, out var lista))
            return null;
        var chave = Normalizar(municipio);
        return lista.FirstOrDefault(m => Normalizar(m) == chave);
    }

    public static bool Existe(Provincia provincia, string? municipio) =>
        NormalizarOuNull(provincia, municipio) is not null;

    private static string Normalizar(string texto)
    {
        var compacto = string.Join(' ', texto.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        var normal = compacto.Normalize(NormalizationForm.FormD);
        return new string(normal
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            .ToArray())
            .ToLowerInvariant();
    }
}
