using System.Text.Json;

namespace CadeLabs.Application.DTOs.Request;

/// <param name="Geometria">GeoJSON Point ou Polygon (WGS84, [longitude, latitude]).</param>
public record DefinirGeometriaRequest(JsonElement Geometria);
