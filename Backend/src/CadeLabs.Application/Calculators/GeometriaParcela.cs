using System.Globalization;
using System.Text.Json;
using CadeLabs.Domain.Exceptions;

namespace CadeLabs.Application.Calculators;

/// <summary>Onde está a lavra: um ponto ou um polígono desenhado no mapa (WGS84). Área medida só no polígono.</summary>
public record GeometriaParcela(double Latitude, double Longitude, IReadOnlyList<(double Lat, double Lon)> Vertices, decimal? AreaHa, string GeoJson)
{
    public const string Invalida = "GEOMETRIA_INVALIDA";
    private const int MaxVertices = 500;
    private const double RaioTerraM = 6371008.8;

    public bool EhPoligono => Vertices.Count > 0;

    /// <summary>Lê um GeoJSON Point ou Polygon (sem buracos) e devolve o centro, os vértices e a área.</summary>
    public static GeometriaParcela Ler(JsonElement geometria)
    {
        try
        {
            var tipo = geometria.GetProperty("type").GetString();
            var c = geometria.GetProperty("coordinates");
            if (tipo == "Point")
            {
                var (lat, lon) = Ponto(c);
                return DePonto(lat, lon);
            }
            if (tipo != "Polygon") throw Erro("Marque um ponto ou desenhe um polígono.");
            if (c.GetArrayLength() != 1) throw Erro("O polígono da parcela não pode ter buracos.");
            var v = c[0].EnumerateArray().Select(Ponto).ToList();
            if (v.Count > 1 && v[0] == v[^1]) v.RemoveAt(v.Count - 1);
            if (v.Count is < 3 or > MaxVertices) throw Erro($"O polígono precisa de 3 a {MaxVertices} pontos.");
            if (Cruza(v)) throw Erro("As linhas do polígono cruzam-se: desenhe o contorno da lavra sem cruzamentos.");
            var (area, cLat, cLon) = AreaECentro(v);
            if (area <= 0) throw Erro("O polígono não tem área.");
            return new(cLat, cLon, v, Math.Round((decimal)(area / 10_000d), 4, MidpointRounding.AwayFromZero), Serializar(v));
        }
        catch (Exception e) when (e is KeyNotFoundException or InvalidOperationException or FormatException or IndexOutOfRangeException)
        {
            throw Erro("GeoJSON inválido: use Point ou Polygon com [longitude, latitude].");
        }
    }

    public static GeometriaParcela Ler(string geoJson)
    {
        try { using var d = JsonDocument.Parse(geoJson); return Ler(d.RootElement); }
        catch (JsonException) { throw Erro("GeoJSON inválido."); }
    }

    public static GeometriaParcela DePonto(double lat, double lon)
    {
        Validar(lat, lon);
        return new(lat, lon, [], null, $$"""{"type":"Point","coordinates":[{{N(lon)}},{{N(lat)}}]}""");
    }

    private static (double, double) Ponto(JsonElement p)
    {
        double lon = p[0].GetDouble(), lat = p[1].GetDouble();
        Validar(lat, lon);
        return (lat, lon);
    }

    private static void Validar(double lat, double lon)
    {
        if (!double.IsFinite(lat) || !double.IsFinite(lon) || lat is < -90 or > 90 || lon is < -180 or > 180) throw Erro("Coordenadas fora do mapa.");
    }

    /// <summary>Área em m² e centro, numa projecção local de igual área (erro &lt; 0,1 % em parcelas de poucos km).</summary>
    private static (double Area, double Lat, double Lon) AreaECentro(IReadOnlyList<(double Lat, double Lon)> v)
    {
        double lat0 = v.Average(p => p.Lat), lon0 = v.Average(p => p.Lon), k = Math.PI / 180 * RaioTerraM, cos = Math.Cos(lat0 * Math.PI / 180);
        var xy = v.Select(p => (X: (p.Lon - lon0) * k * cos, Y: (p.Lat - lat0) * k)).ToList();
        double a = 0, cx = 0, cy = 0;
        for (int i = 0, j = xy.Count - 1; i < xy.Count; j = i++)
        {
            var f = xy[j].X * xy[i].Y - xy[i].X * xy[j].Y;
            a += f; cx += (xy[j].X + xy[i].X) * f; cy += (xy[j].Y + xy[i].Y) * f;
        }
        if (Math.Abs(a) < 1e-6) return (0, lat0, lon0);
        return (Math.Abs(a) / 2, Math.Round(lat0 + cy / (3 * a) / k, 6), Math.Round(lon0 + cx / (3 * a) / (k * cos), 6));
    }

    private static bool Cruza(IReadOnlyList<(double Lat, double Lon)> v)
    {
        static double Lado((double Lat, double Lon) a, (double Lat, double Lon) b, (double Lat, double Lon) c) =>
            (b.Lon - a.Lon) * (c.Lat - a.Lat) - (b.Lat - a.Lat) * (c.Lon - a.Lon);
        var n = v.Count;
        for (var i = 0; i < n; i++)
            for (var j = i + 2; j < n; j++)
            {
                if (i == 0 && j == n - 1) continue; // lados vizinhos
                (double, double) a = v[i], b = v[(i + 1) % n], c = v[j], d = v[(j + 1) % n];
                if (Lado(a, b, c) * Lado(a, b, d) < 0 && Lado(c, d, a) * Lado(c, d, b) < 0) return true;
            }
        return false;
    }

    private static string Serializar(IReadOnlyList<(double Lat, double Lon)> v) =>
        $$"""{"type":"Polygon","coordinates":[[{{string.Join(",", v.Append(v[0]).Select(p => $"[{N(p.Lon)},{N(p.Lat)}]"))}}]]}""";

    private static string N(double x) => Math.Round(x, 6).ToString("0.######", CultureInfo.InvariantCulture);
    private static ValidacaoException Erro(string m) => new(Invalida, "geometria", m);
}
