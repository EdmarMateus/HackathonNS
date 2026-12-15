using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;

namespace CadeLabs.Tests;

/// <summary>Swagger com o botão Authorize (Bearer JWT, só o token) e endpoints públicos sem token.</summary>
public class SwaggerBearerTests
{
    [Fact]
    public async Task EsquemaBearer_HttpJwt_ERequisitoGlobal()
    {
        using var f = new ApiFactory().WithWebHostBuilder(b => b.UseSetting("Swagger:Enabled", "true"));
        var raiz = JsonDocument.Parse(await f.CreateClient().GetStringAsync("/swagger/v1/swagger.json")).RootElement;

        var esquema = raiz.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer");
        Assert.Equal("http", esquema.GetProperty("type").GetString());
        Assert.Equal("bearer", esquema.GetProperty("scheme").GetString());
        Assert.Equal("JWT", esquema.GetProperty("bearerFormat").GetString());
        Assert.Contains(raiz.GetProperty("security").EnumerateArray(), r => r.TryGetProperty("Bearer", out _));

        // Os públicos continuam a responder sem token.
        var http = f.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/api/v1/perfilutilizador")).StatusCode);
        var entrar = await http.PostAsJsonAsync("/api/v1/auth/entrar", new { email = "ninguem@nossa.ao", palavraPasse = "errada-errada" });
        Assert.Equal(HttpStatusCode.Unauthorized, entrar.StatusCode); // credenciais erradas, não falta de token
        Assert.Contains("CREDENCIAIS_INVALIDAS", await entrar.Content.ReadAsStringAsync());
    }
}
