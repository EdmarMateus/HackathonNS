using System.Globalization;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Models;

/// <summary>
/// De onde vem a chuva de uma lavra: uma estação (a menos do raio máximo do produto) ou uma célula da grelha CHIRPS.
/// <paramref name="Id"/> é nulo numa célula que ainda não existe na BD (só é criada ao contratar ou ao receber chuva).
/// </summary>
public record FonteChuva(
    TipoFonteChuva Tipo,
    Guid? Id,
    string Codigo,
    string Nome,
    double DistanciaKm,
    bool LocalizacaoAproximada,
    Provincia Provincia,
    string RegiaoCodigo,
    bool Demo,
    double Latitude,
    double Longitude)
{
    public const string PrefixoCelula = "CHIRPS:";

    public static FonteChuva DeEstacao(EstacaoMeteorologica e, double distanciaKm, bool aproximada) =>
        new(e.Tipo, e.Id, e.Codigo ?? e.Id.ToString(), e.Nome, distanciaKm, aproximada, e.Provincia,
            CatalogoProvincias.Obter(e.Provincia).RegiaoCodigo, e.Demo, e.Latitude, e.Longitude);

    /// <summary>Frase para o aviso de risco de base: "estação INAMET Lubango, a 7 km" / "grelha de satélite CHIRPS, célula de cerca de 5 km".</summary>
    public string Descricao()
    {
        var onde = Tipo == TipoFonteChuva.ChirpsGrade
            ? $"grelha de satélite CHIRPS, célula de cerca de 5 km (centro da célula a {Math.Round(DistanciaKm):0} km)"
            : $"{(Demo ? "estação de exemplo" : "estação")} {Nome.Replace("[DEMO] ", "")}, a {Math.Round(DistanciaKm):0} km";
        return LocalizacaoAproximada ? $"{onde} do centro da província (a lavra não tem GPS; distância aproximada)" : onde;
    }

    /// <summary>Célula da grelha (resolução em graus) que contém o ponto. Código "CHIRPS:-14.925:13.475" (centro da célula).</summary>
    public static (string Codigo, double Lat, double Lon) Celula(double lat, double lon, double resolucao)
    {
        double Centro(double v) => Math.Round(Math.Floor(v / resolucao) * resolucao + resolucao / 2, 4);
        var (cLat, cLon) = (Centro(lat), Centro(lon));
        return ($"{PrefixoCelula}{cLat.ToString("0.000", CultureInfo.InvariantCulture)}:{cLon.ToString("0.000", CultureInfo.InvariantCulture)}", cLat, cLon);
    }

    /// <summary>Lê "CHIRPS:-14.925:13.475", "-14.925:13.475" ou "-14.925,13.475".</summary>
    public static (double Lat, double Lon)? LerCelula(string? id)
    {
        if (string.IsNullOrWhiteSpace(id)) return null;
        var t = id.Trim();
        if (t.StartsWith(PrefixoCelula, StringComparison.OrdinalIgnoreCase)) t = t[PrefixoCelula.Length..];
        var partes = t.Split([':', ',', ';', ' '], StringSplitOptions.RemoveEmptyEntries);
        if (partes.Length != 2) return null;
        return double.TryParse(partes[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var lat)
               && double.TryParse(partes[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var lon)
            ? (lat, lon) : null;
    }

    public static string NomeCelula(string codigo) => $"Grelha de satélite CHIRPS (célula {codigo[PrefixoCelula.Length..].Replace(":", ", ")})";
}
