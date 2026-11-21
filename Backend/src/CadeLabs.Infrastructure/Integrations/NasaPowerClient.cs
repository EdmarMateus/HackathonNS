using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using CadeLabs.Domain.Rules;

namespace CadeLabs.Infrastructure.Integrations;

public sealed class NasaPowerClient(HttpClient http)
{
    public async Task<IReadOnlyList<DiaObservado>> ObterPrecipitacaoDiaria(decimal latitude, decimal longitude,
        DateOnly inicio, DateOnly fim, CancellationToken ct)
    {
        if (inicio < new DateOnly(1981, 1, 1) || fim > DateOnly.FromDateTime(DateTime.UtcNow))
            throw new InvalidOperationException("NASA POWER daily precipitation is available from 1981 to near real time; future dates cannot settle a claim.");
        var url = $"https://power.larc.nasa.gov/api/temporal/daily/point?parameters=PRECTOTCORR&community=AG&longitude={longitude.ToString(CultureInfo.InvariantCulture)}&latitude={latitude.ToString(CultureInfo.InvariantCulture)}&start={inicio:yyyyMMdd}&end={fim:yyyyMMdd}&format=JSON&time-standard=UTC";
        using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();
        using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var json = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        if (!json.RootElement.TryGetProperty("properties", out var properties) ||
            !properties.TryGetProperty("parameter", out var parameter) ||
            !parameter.TryGetProperty("PRECTOTCORR", out var values))
            throw new InvalidDataException("NASA POWER response did not contain PRECTOTCORR daily values.");
        var result = new List<DiaObservado>();
        foreach (var item in values.EnumerateObject())
        {
            if (!DateOnly.TryParseExact(item.Name, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)) continue;
            decimal? value = null;
            if (item.Value.ValueKind == JsonValueKind.Number && item.Value.TryGetDecimal(out var raw) && raw >= 0 && raw != -999m) value = raw;
            result.Add(new DiaObservado(date, value));
        }
        return result;
    }
}
