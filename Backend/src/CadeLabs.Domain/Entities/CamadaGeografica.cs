using CadeLabs.Domain.Entities.Common;

namespace CadeLabs.Domain.Entities;

/// <summary>
/// Camada GeoJSON recebida (ex.: limites agrícolas do GGPEN), guardada tal como chegou e identificada pelo hash.
/// Serve para validar se o ponto de uma parcela cai dentro dos limites.
/// </summary>
public class CamadaGeografica : BaseEntity
{
    public string Nome { get; set; } = string.Empty;
    /// <summary>Quem a entregou (ex.: "GGPEN").</summary>
    public string Origem { get; set; } = string.Empty;
    public string HashSha256 { get; set; } = string.Empty;
    /// <summary>O GeoJSON original (FeatureCollection, Feature ou geometria).</summary>
    public string GeoJson { get; set; } = string.Empty;
    public int NumeroPoligonos { get; set; }
    public DateTime RecebidoEm { get; set; }
    public string RecebidoPor { get; set; } = string.Empty;
}
