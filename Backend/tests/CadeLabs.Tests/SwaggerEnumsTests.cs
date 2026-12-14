using System.Text.Json;
using Microsoft.AspNetCore.Hosting;

namespace CadeLabs.Tests;

/// <summary>O Swagger publica todos os enums do domínio em texto, com os rótulos e com os anuláveis marcados.</summary>
public class SwaggerEnumsTests
{
    private static async Task<JsonElement> SwaggerAsync()
    {
        using var f = new ApiFactory().WithWebHostBuilder(b => b.UseSetting("Swagger:Enabled", "true"));
        var json = await f.CreateClient().GetStringAsync("/swagger/v1/swagger.json");
        return JsonDocument.Parse(json).RootElement.Clone();
    }

    [Fact]
    public async Task TodosOsEnumsDoDominio_EstaoNoSwaggerComValoresEmTexto()
    {
        var esquemas = (await SwaggerAsync()).GetProperty("components").GetProperty("schemas");
        var enums = typeof(CadeLabs.Domain.Enums.PapelFonte).Assembly.GetExportedTypes().Where(t => t.IsEnum).ToList();

        Assert.NotEmpty(enums);
        foreach (var e in enums)
        {
            Assert.True(esquemas.TryGetProperty(e.Name, out var s), $"Enum {e.Name} não está em components/schemas.");
            Assert.Equal("string", s.GetProperty("type").GetString());
            Assert.Equal(Enum.GetNames(e), s.GetProperty("enum").EnumerateArray().Select(v => v.GetString()!));
        }
    }

    [Fact]
    public async Task RotulosEAnulaveis()
    {
        var esquemas = (await SwaggerAsync()).GetProperty("components").GetProperty("schemas");

        var rotulos = esquemas.GetProperty("Provincia").GetProperty("x-enum-descriptions").EnumerateArray().Select(v => v.GetString()).ToList();
        Assert.Contains("Huíla", rotulos);

        var papel = esquemas.GetProperty("AlterarPapelAtribuicaoRequest").GetProperty("properties").GetProperty("papel");
        Assert.True(papel.GetProperty("nullable").GetBoolean());
        Assert.Equal("#/components/schemas/PapelFonte", papel.GetProperty("allOf")[0].GetProperty("$ref").GetString());
        Assert.False(papel.TryGetProperty("enum", out _)); // a lista vive só no esquema do enum
    }
}
