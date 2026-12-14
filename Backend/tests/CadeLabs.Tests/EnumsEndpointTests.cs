using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CadeLabs.Application.DTOs.Response;
using Microsoft.AspNetCore.Hosting;

namespace CadeLabs.Tests;

/// <summary>Grupo "Enums" da API: todos os enums do domínio com valor e rótulo, e o grupo visível no Swagger.</summary>
public class EnumsEndpointTests : IClassFixture<ApiFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly ApiFactory _factory;
    public EnumsEndpointTests(ApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Todos_TemCadaEnumDoDominioComCodigoERotulo()
    {
        var todos = (await _factory.CreateClient().GetFromJsonAsync<Dictionary<string, List<OpcaoResponse>>>("/api/v1/enums", Json))!;
        var enums = typeof(CadeLabs.Domain.Enums.PapelFonte).Assembly.GetExportedTypes().Where(t => t.IsEnum).ToList();

        Assert.Equal(enums.Select(e => e.Name).Order(), todos.Keys.Order());
        Assert.Contains(todos["Provincia"], o => o.Codigo == "Huila" && o.Nome == "Huíla");
        Assert.Equal(["Principal", "Confirmacao", "Contingencia", "Sombra", "Desactivada"], todos["PapelFonte"].Select(o => o.Codigo));
    }

    [Fact]
    public async Task PorNome_IgnoraMaiusculas_EDesconhecidoDa404()
    {
        var http = _factory.CreateClient();
        var metodos = (await http.GetFromJsonAsync<List<OpcaoResponse>>("/api/v1/enums/metodocalibracao", Json))!;
        Assert.Equal(["Nenhuma", "FactorMultiplicativo", "MapeamentoPorQuantis"], metodos.Select(o => o.Codigo));

        Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync("/api/v1/enums/NaoExiste")).StatusCode);
    }

    [Fact]
    public async Task Swagger_TemOGrupoEnums()
    {
        using var f = _factory.WithWebHostBuilder(b => b.UseSetting("Swagger:Enabled", "true"));
        using var doc = JsonDocument.Parse(await f.CreateClient().GetStringAsync("/swagger/v1/swagger.json"));
        var tags = doc.RootElement.GetProperty("paths").GetProperty("/api/v1/enums").GetProperty("get").GetProperty("tags");
        Assert.Equal("Enums", tags[0].GetString());
    }
}
