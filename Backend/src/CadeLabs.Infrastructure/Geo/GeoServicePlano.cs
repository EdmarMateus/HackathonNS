using System.Globalization;
using System.Text.Json;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Models;

namespace CadeLabs.Infrastructure.Geo;

/// <summary>
/// Geometria plana em graus WGS84, sem dependências: ray casting (par-ímpar) com caixa envolvente como pré-filtro.
/// Um ponto exactamente na fronteira (exterior ou buraco) conta como dentro. Serve para "está dentro?", nunca para áreas.
/// </summary>
public sealed class GeoServicePlano : IGeoService
{
    /// <summary>Tolerância em graus para "em cima da fronteira" (≈ 1 mm): só absorve erro de vírgula flutuante.</summary>
    private const double Epsilon = 1e-8;

    // Caixa larga de Angola (incluindo Cabinda), para detectar ordem [lat, lon] trocada.
    private static readonly CaixaGeo Angola = new(11.5, -18.5, 24.5, -4.3);

    public double DistanciaKm(double latitude1, double longitude1, double latitude2, double longitude2) =>
        DistanciaCalculator.Km(latitude1, longitude1, latitude2, longitude2);

    public FeatureGeo? Encontrar(IReadOnlyList<FeatureGeo> features, double latitude, double longitude) =>
        features.FirstOrDefault(f => Contem(f, latitude, longitude));

    public bool Contem(FeatureGeo feature, double latitude, double longitude)
    {
        if (!feature.Caixa.Contem(latitude, longitude)) return false;
        var p = new PontoGeo(longitude, latitude);
        foreach (var poligono in feature.Poligonos)
        {
            var exterior = Posicao(poligono.Exterior, p);
            if (exterior == Lugar.Fora) continue;
            if (exterior == Lugar.Fronteira) return true;
            if (poligono.Buracos.All(b => Posicao(b, p) != Lugar.Dentro)) return true;
        }
        return false;
    }

    private enum Lugar { Fora, Dentro, Fronteira }

    private static Lugar Posicao(IReadOnlyList<PontoGeo> anel, PontoGeo p)
    {
        var dentro = false;
        for (int i = 0, j = anel.Count - 1; i < anel.Count; j = i++)
        {
            var a = anel[i];
            var b = anel[j];
            if (NoSegmento(a, b, p)) return Lugar.Fronteira;
            if ((a.Latitude > p.Latitude) != (b.Latitude > p.Latitude))
            {
                var x = (b.Longitude - a.Longitude) * (p.Latitude - a.Latitude) / (b.Latitude - a.Latitude) + a.Longitude;
                if (p.Longitude < x) dentro = !dentro;
            }
        }
        return dentro ? Lugar.Dentro : Lugar.Fora;
    }

    private static bool NoSegmento(PontoGeo a, PontoGeo b, PontoGeo p)
    {
        var cruz = (b.Longitude - a.Longitude) * (p.Latitude - a.Latitude) - (b.Latitude - a.Latitude) * (p.Longitude - a.Longitude);
        if (Math.Abs(cruz) > Epsilon) return false;
        return p.Longitude >= Math.Min(a.Longitude, b.Longitude) - Epsilon && p.Longitude <= Math.Max(a.Longitude, b.Longitude) + Epsilon
            && p.Latitude >= Math.Min(a.Latitude, b.Latitude) - Epsilon && p.Latitude <= Math.Max(a.Latitude, b.Latitude) + Epsilon;
    }

    public LeituraGeoJson LerGeoJson(string geoJson)
    {
        var erros = new Dictionary<string, string[]>();
        var avisos = new List<string>();
        var features = new List<FeatureGeo>();
        JsonDocument doc;
        try { doc = JsonDocument.Parse(geoJson); }
        catch (JsonException e)
        {
            erros["geojson"] = [$"GEOJSON_INVALIDO: não é JSON válido ({e.Message})."];
            return new LeituraGeoJson(features, erros, avisos);
        }

        using (doc)
        {
            var raiz = doc.RootElement;
            var tipo = Texto(raiz, "type");
            var lista = new List<(string Caminho, JsonElement Geometria, JsonElement? Propriedades)>();
            switch (tipo)
            {
                case "FeatureCollection" when raiz.TryGetProperty("features", out var fs) && fs.ValueKind == JsonValueKind.Array:
                    var i = 0;
                    foreach (var f in fs.EnumerateArray())
                    {
                        if (f.TryGetProperty("geometry", out var g) && g.ValueKind == JsonValueKind.Object)
                            lista.Add(($"features[{i}].geometry", g, f.TryGetProperty("properties", out var pr) ? pr : null));
                        else avisos.Add($"features[{i}] sem geometria: ignorada.");
                        i++;
                    }
                    break;
                case "Feature" when raiz.TryGetProperty("geometry", out var g1) && g1.ValueKind == JsonValueKind.Object:
                    lista.Add(("geometry", g1, raiz.TryGetProperty("properties", out var p1) ? p1 : null));
                    break;
                case "Polygon" or "MultiPolygon":
                    lista.Add(("geometria", raiz, null));
                    break;
                default:
                    erros["type"] = ["GEOJSON_INVALIDO: esperava FeatureCollection, Feature, Polygon ou MultiPolygon."];
                    return new LeituraGeoJson(features, erros, avisos);
            }

            var todos = new List<PontoGeo>();
            foreach (var (caminho, g, props) in lista)
            {
                var tipoG = Texto(g, "type");
                if (tipoG is not ("Polygon" or "MultiPolygon"))
                {
                    avisos.Add($"{caminho}: geometria {tipoG ?? "sem tipo"} ignorada (só Polygon e MultiPolygon delimitam áreas).");
                    continue;
                }
                if (!g.TryGetProperty("coordinates", out var c) || c.ValueKind != JsonValueKind.Array)
                { erros[caminho] = ["GEOJSON_INVALIDO: sem coordinates."]; continue; }

                var poligonos = new List<PoligonoGeo>();
                var problema = tipoG == "Polygon"
                    ? LerPoligono(c, poligonos)
                    : c.EnumerateArray().Select(pc => LerPoligono(pc, poligonos)).FirstOrDefault(e => e is not null);
                if (problema is not null) { erros[caminho] = [$"GEOJSON_INVALIDO: {problema}"]; continue; }

                var pontos = poligonos.SelectMany(p => p.Exterior).ToList();
                todos.AddRange(pontos);
                var caixa = new CaixaGeo(pontos.Min(p => p.Longitude), pontos.Min(p => p.Latitude), pontos.Max(p => p.Longitude), pontos.Max(p => p.Latitude));
                features.Add(new FeatureGeo(features.Count, poligonos, Propriedades(props), caixa));
            }

            if (features.Count == 0 && erros.Count == 0)
                erros["geojson"] = ["GEOJSON_SEM_POLIGONOS: não há nenhum Polygon nem MultiPolygon."];

            // Ordem trocada: todos os pontos caem em Angola se lidos como [lat, lon] e nenhum como [lon, lat].
            if (todos.Count > 0 && !todos.Any(p => Angola.Contem(p.Latitude, p.Longitude))
                && todos.All(p => Angola.Contem(p.Longitude, p.Latitude)))
                avisos.Add("GEOJSON_ORDEM_SUSPEITA: as coordenadas parecem estar em [latitude, longitude]; o GeoJSON usa [longitude, latitude]. Confirme com quem entregou.");
        }
        return new LeituraGeoJson(features, erros, avisos);
    }

    private static string? LerPoligono(JsonElement aneis, List<PoligonoGeo> destino)
    {
        if (aneis.ValueKind != JsonValueKind.Array || aneis.GetArrayLength() == 0) return "polígono sem anéis.";
        var lidos = new List<IReadOnlyList<PontoGeo>>();
        foreach (var anel in aneis.EnumerateArray())
        {
            if (anel.ValueKind != JsonValueKind.Array || anel.GetArrayLength() < 4)
                return "cada anel precisa de pelo menos 4 posições (o primeiro ponto repete-se no fim).";
            var pontos = new List<PontoGeo>();
            foreach (var pos in anel.EnumerateArray())
            {
                if (pos.ValueKind != JsonValueKind.Array || pos.GetArrayLength() < 2
                    || pos[0].ValueKind != JsonValueKind.Number || pos[1].ValueKind != JsonValueKind.Number)
                    return "posição inválida: use [longitude, latitude].";
                var lon = pos[0].GetDouble();
                var lat = pos[1].GetDouble();
                if (lon is < -180 or > 180 || lat is < -90 or > 90)
                    return $"coordenada fora do intervalo WGS84: [{lon.ToString(CultureInfo.InvariantCulture)}, {lat.ToString(CultureInfo.InvariantCulture)}].";
                pontos.Add(new PontoGeo(lon, lat));
            }
            if (pontos[0] != pontos[^1]) return "anel não fechado: o último ponto tem de ser igual ao primeiro.";
            lidos.Add(pontos);
        }
        destino.Add(new PoligonoGeo(lidos[0], lidos.Skip(1).ToList()));
        return null;
    }

    private static string? Texto(JsonElement e, string nome) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(nome, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static IReadOnlyDictionary<string, string?> Propriedades(JsonElement? props)
    {
        var d = new Dictionary<string, string?>();
        if (props is { ValueKind: JsonValueKind.Object } p)
            foreach (var x in p.EnumerateObject())
                d[x.Name] = x.Value.ValueKind switch
                {
                    JsonValueKind.String => x.Value.GetString(),
                    JsonValueKind.Null => null,
                    _ => x.Value.GetRawText()
                };
        return d;
    }
}
