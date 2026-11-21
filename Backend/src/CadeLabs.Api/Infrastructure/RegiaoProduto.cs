using System.Text.Json;

namespace CadeLabs.Api.Infrastructure;

public static class RegiaoProduto
{
    public static bool TryBounds(string json, out decimal latMin, out decimal latMax, out decimal lonMin, out decimal lonMax)
    {
        latMin = latMax = lonMin = lonMax = 0;
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Object) return false;
        return Read(root, "latitudeMin", out latMin) && Read(root, "latitudeMax", out latMax) &&
               Read(root, "longitudeMin", out lonMin) && Read(root, "longitudeMax", out lonMax) &&
               latMin >= -90 && latMax <= 90 && latMin <= latMax && lonMin >= -180 && lonMax < 180 && lonMin <= lonMax;
    }

    private static bool Read(JsonElement root, string name, out decimal value)
    {
        value = 0;
        foreach (var p in root.EnumerateObject())
            if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase))
                return p.Value.ValueKind == JsonValueKind.Number && p.Value.TryGetDecimal(out value);
        return false;
    }
}
