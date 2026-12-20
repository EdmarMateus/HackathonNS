using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace CadeLabs.Tests;

/// <summary>Parâmetros do gate e camadas geográficas enviadas pela API (BD em memória).</summary>
public class CamadasParametrosEndpointTests : IAsyncLifetime
{
    private readonly ApiFactory _factory = new();
    private HttpClient _http = null!;

    public async Task InitializeAsync()
    {
        await _factory.SemearAsync();
        _http = _factory.CreateClientFuncionario();
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    private static async Task<JsonElement> Json(HttpResponseMessage r, HttpStatusCode esperado)
    {
        var texto = await r.Content.ReadAsStringAsync();
        Assert.True(r.StatusCode == esperado, $"{(int)r.StatusCode}: {texto}");
        return JsonDocument.Parse(texto).RootElement.Clone();
    }

    [Fact]
    public async Task Parametros_SeedComOsCincoCriteriosDoGate()
    {
        var ps = await Json(await _http.GetAsync("/api/v1/parametros"), HttpStatusCode.OK);
        Assert.Equal(5, ps.EnumerateArray().Count(p => p.GetProperty("codigo").GetString()!.StartsWith("FONTE_GATE_")));
        Assert.All(ps.EnumerateArray().Where(p => p.GetProperty("codigo").GetString()!.StartsWith("FONTE_GATE_")),
            p => Assert.Equal("Provisorio", p.GetProperty("estado").GetString()));

    }

    [Fact]
    public async Task Camada_GeoJson_ValidaOPonto()
    {
        const string geo = """
            { "type": "FeatureCollection", "features": [ { "type": "Feature", "properties": { "nome": "Perímetro irrigado" },
              "geometry": { "type": "Polygon", "coordinates": [[[13.0,-15.5],[14.0,-15.5],[14.0,-14.5],[13.0,-14.5],[13.0,-15.5]]] } } ] }
            """;
        var c = await Json(await _http.PostAsync("/api/v1/camadas?nome=Limites&origem=GGPEN", new StringContent(geo, Encoding.UTF8, "application/geo+json")),
            HttpStatusCode.Created);
        var id = c.GetProperty("id").GetString();
        var dentro = await Json(await _http.GetAsync($"/api/v1/camadas/{id}/contem?latitude=-14.9177&longitude=13.4925"), HttpStatusCode.OK);
        var fora = await Json(await _http.GetAsync($"/api/v1/camadas/{id}/contem?latitude=-8.8&longitude=13.2"), HttpStatusCode.OK);
        Assert.True(dentro.GetProperty("dentro").GetBoolean());
        Assert.False(fora.GetProperty("dentro").GetBoolean());

        var invalido = await _http.PostAsync("/api/v1/camadas", new StringContent("""{ "type": "Polygon", "coordinates": [[[1,2],[3,4]]] }""", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, invalido.StatusCode);
    }
}
