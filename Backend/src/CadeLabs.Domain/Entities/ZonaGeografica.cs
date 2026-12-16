using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

/// <summary>
/// Zona para a cobertura de dados (hoje só províncias, Lei 14/24). O estado de cobertura não se guarda aqui: calcula-se sempre
/// a partir das estações e das células. A geometria vem de um ficheiro lido em tempo de execução (nunca do código) e pode faltar:
/// nesse caso o mapa mostra só o centroide. Código único (o nome da província no enum, ex.: "IcoloEBengo").
/// </summary>
public class ZonaGeografica : BaseEntity
{
    public string Codigo { get; set; } = string.Empty;
    public string Nome { get; set; } = string.Empty;
    public NivelZona Nivel { get; set; } = NivelZona.Provincia;
    /// <summary>Província correspondente (nível Provincia).</summary>
    public Provincia? Provincia { get; set; }
    public double CentroideLatitude { get; set; }
    public double CentroideLongitude { get; set; }
    /// <summary>De onde vem o centroide (ex.: "Capital provincial: Lubango" ou "aproximado, a confirmar").</summary>
    public string CentroideOrigem { get; set; } = string.Empty;
    /// <summary>Geometria GeoJSON (Polygon ou MultiPolygon), sem Feature à volta. Nula quando não há polígono próprio.</summary>
    public string? GeometriaGeoJson { get; set; }
    /// <summary>O polígono é anterior à Lei 14/24 (ex.: Luanda ainda inclui Icolo e Bengo): o "está dentro?" é aproximado.</summary>
    public bool LimiteAnterior2024 { get; set; }
    public string? FonteLimites { get; set; }
    public string? Licenca { get; set; }
}
