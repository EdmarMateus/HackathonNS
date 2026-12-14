using System.Net.Http.Json;
using System.Text.Json;
using CadeLabs.Application.DTOs.Response;
using Microsoft.AspNetCore.Hosting;

namespace CadeLabs.Tests;

/// <summary>Grupo "Enums": cada enum do domínio tem o seu GET em /api/v1/{nomedoenum}, com código e rótulo.</summary>
public class EnumsEndpointTests : IClassFixture<ApiFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly List<Type> Enums =
        typeof(CadeLabs.Domain.Enums.PapelFonte).Assembly.GetExportedTypes().Where(t => t.IsEnum).ToList();
    private readonly ApiFactory _factory;
    public EnumsEndpointTests(ApiFactory factory) => _factory = factory;

    [Fact]
    public async Task CadaEnumDoDominio_TemOSeuGetComOsValores()
    {
        var http = _factory.CreateClient();
        Assert.NotEmpty(Enums);
        foreach (var e in Enums)
        {
            var r = await http.GetAsync($"/api/v1/{e.Name.ToLowerInvariant()}");
            Assert.True(r.IsSuccessStatusCode, $"GET /api/v1/{e.Name.ToLowerInvariant()} devolveu {(int)r.StatusCode}.");
            var valores = (await r.Content.ReadFromJsonAsync<List<OpcaoResponse>>(Json))!;
            Assert.NotEmpty(valores);
            Assert.All(valores, v => Assert.True(Enum.IsDefined(e, Enum.Parse(e, v.Codigo)), $"{e.Name}: {v.Codigo}"));
        }
    }

    [Fact]
    public async Task ValoresTrazemORotulo()
    {
        var http = _factory.CreateClient();
        Assert.Contains((await http.GetFromJsonAsync<List<OpcaoResponse>>("/api/v1/provincia", Json))!, o => o.Codigo == "Huila" && o.Nome == "Huíla");
        Assert.Equal(["Principal", "Confirmacao", "Contingencia", "Sombra", "Desactivada"],
            (await http.GetFromJsonAsync<List<OpcaoResponse>>("/api/v1/papelfonte", Json))!.Select(o => o.Codigo));
    }

    [Fact]
    public async Task Swagger_TodosNoGrupoEnums()
    {
        using var f = _factory.WithWebHostBuilder(b => b.UseSetting("Swagger:Enabled", "true"));
        using var doc = JsonDocument.Parse(await f.CreateClient().GetStringAsync("/swagger/v1/swagger.json"));
        var paths = doc.RootElement.GetProperty("paths");
        foreach (var e in Enums)
        {
            Assert.True(paths.TryGetProperty($"/api/v1/{e.Name.ToLowerInvariant()}", out var p), $"Falta /api/v1/{e.Name.ToLowerInvariant()} no Swagger.");
            Assert.Equal("Enums", p.GetProperty("get").GetProperty("tags")[0].GetString());
        }
    }
}
