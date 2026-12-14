namespace CadeLabs.Application.Models;

/// <summary>Ponto em graus WGS84. Atenção: no GeoJSON a ordem é [longitude, latitude].</summary>
public readonly record struct PontoGeo(double Longitude, double Latitude);

/// <summary>Caixa envolvente (pré-filtro barato antes do teste do polígono).</summary>
public readonly record struct CaixaGeo(double MinLongitude, double MinLatitude, double MaxLongitude, double MaxLatitude)
{
    public bool Contem(double latitude, double longitude) =>
        longitude >= MinLongitude && longitude <= MaxLongitude && latitude >= MinLatitude && latitude <= MaxLatitude;
}

/// <summary>Polígono com anel exterior e buracos (anéis fechados).</summary>
public record PoligonoGeo(IReadOnlyList<PontoGeo> Exterior, IReadOnlyList<IReadOnlyList<PontoGeo>> Buracos);

/// <summary>Uma feature com um ou mais polígonos (Polygon ou MultiPolygon) e as propriedades em texto.</summary>
public record FeatureGeo(int Indice, IReadOnlyList<PoligonoGeo> Poligonos, IReadOnlyDictionary<string, string?> Propriedades, CaixaGeo Caixa);

/// <param name="Erros">Por campo (ex.: "features[3].geometry"): impedem o uso da camada.</param>
/// <param name="Avisos">Não impedem, mas têm de ser vistos (ex.: ordem lat/lon suspeita, geometrias ignoradas).</param>
public record LeituraGeoJson(IReadOnlyList<FeatureGeo> Features, IReadOnlyDictionary<string, string[]> Erros, IReadOnlyList<string> Avisos);
