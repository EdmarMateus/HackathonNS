using CadeLabs.Application.Models;

namespace CadeLabs.Application.Interfaces;

/// <summary>
/// Operações geográficas, sem estado. A implementação actual trata WGS84 como plano: serve para "está dentro?",
/// nunca para áreas. Se forem precisas áreas ou projecções, troca-se por NetTopologySuite ou PostGIS atrás desta interface.
/// </summary>
public interface IGeoService
{
    /// <summary>Lê Polygon e MultiPolygon de um GeoJSON (FeatureCollection, Feature ou geometria). Outras geometrias são ignoradas com aviso.</summary>
    LeituraGeoJson LerGeoJson(string geoJson);
    /// <summary>Ponto dentro da feature (fronteira conta como dentro; dentro de um buraco é fora).</summary>
    bool Contem(FeatureGeo feature, double latitude, double longitude);
    /// <summary>Primeira feature que contém o ponto, se houver.</summary>
    FeatureGeo? Encontrar(IReadOnlyList<FeatureGeo> features, double latitude, double longitude);
    /// <summary>Distância em linha recta (haversine), em km.</summary>
    double DistanciaKm(double latitude1, double longitude1, double latitude2, double longitude2);
}
