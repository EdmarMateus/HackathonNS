using System.Net;
using System.Text.Json;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace CadeLabs.Tests;

public sealed class FoundationTests
{
    [Fact]
    public async Task MissingDatabaseConfigurationReturnsActionable503AndHealthRemainsAvailable()
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?> { ["ConnectionStrings:DefaultConnection"] = null })));
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/health")).StatusCode);
        var response = await client.GetAsync("/api/v1/ready");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("DATABASE_NOT_CONFIGURED", body.RootElement.GetProperty("code").GetString());

        var post = await client.PostAsJsonAsync("/api/v1/agricultores", new
        {
            nome = "Dalton",
            telefone = "932802580",
            email = "dalton@example.test"
        });
        Assert.Equal(HttpStatusCode.ServiceUnavailable, post.StatusCode);
        Assert.Equal("application/problem+json", post.Content.Headers.ContentType?.MediaType);
        using var postBody = JsonDocument.Parse(await post.Content.ReadAsStringAsync());
        Assert.Equal("DATABASE_NOT_CONFIGURED", postBody.RootElement.GetProperty("code").GetString());
        Assert.Equal(post.Headers.GetValues("X-Correlation-ID").Single(),
            postBody.RootElement.GetProperty("correlationId").GetString());
    }

    [Fact]
    public async Task ProductionDoesNotExposeSwaggerOrTrustCallerCorrelation()
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] =
                    "Host=127.0.0.1;Port=1;Database=unavailable;Username=test;Password=test;Timeout=1"
                }));
        });
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Correlation-ID", "untrusted");
        var response = await client.GetAsync("/api/v1/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotEqual("untrusted", response.Headers.GetValues("X-Correlation-ID").Single());
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/swagger/v1/swagger.json")).StatusCode);
    }

    [Fact]
    public async Task DatabaseFailureDoesNotFailLivenessAndErrorsHaveCorrelation()
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] =
                    "Host=127.0.0.1;Port=1;Database=unavailable;Username=test;Password=do-not-expose;Timeout=1"
                }));
        });
        using var client = factory.CreateClient();
        var health = await client.GetAsync("/api/v1/health");
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
        var ready = await client.GetAsync("/api/v1/ready");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, ready.StatusCode);
        var body = await ready.Content.ReadAsStringAsync();
        Assert.DoesNotContain("do-not-expose", body);
        var error = JsonDocument.Parse(body).RootElement;
        Assert.Equal("DEPENDENCY_UNAVAILABLE", error.GetProperty("code").GetString());
        Assert.Equal(ready.Headers.GetValues("X-Correlation-ID").Single(), error.GetProperty("correlationId").GetString());
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/health")).StatusCode);
        var schema = await client.GetStringAsync("/swagger/v1/swagger.json");
        Assert.Contains("/api/v1/ready", schema);
        Assert.Contains("/api/v1/health", schema);
        using var openApi = JsonDocument.Parse(schema);
        var agricultores = openApi.RootElement.GetProperty("paths").GetProperty("/api/v1/agricultores");
        var post = agricultores.GetProperty("post").GetProperty("responses");
        Assert.True(post.TryGetProperty("default", out _));
        Assert.False(post.TryGetProperty("201", out _));
        Assert.False(post.TryGetProperty("400", out _));
        var item = openApi.RootElement.GetProperty("paths").GetProperty("/api/v1/agricultores/{id}");
        Assert.True(item.GetProperty("put").GetProperty("responses").TryGetProperty("200", out _));
        Assert.True(item.TryGetProperty("delete", out _));
        Assert.False(openApi.RootElement.GetProperty("paths").TryGetProperty("/api/v1/farmers", out _));
        var camposPedido = openApi.RootElement.GetProperty("components").GetProperty("schemas")
            .GetProperty("CriarAgricultorPedido").GetProperty("properties");
        Assert.True(camposPedido.TryGetProperty("nome", out _));
        Assert.False(camposPedido.TryGetProperty("nomeCompleto", out _));
    }

    [Fact]
    public async Task DevelopmentPermiteCorsApenasParaOrigensLocais()
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
        using var client = factory.CreateClient();
        using var pedido = new HttpRequestMessage(HttpMethod.Options, "/api/v1/agricultores");
        pedido.Headers.Add("Origin", "http://localhost:5173");
        pedido.Headers.Add("Access-Control-Request-Method", "POST");
        pedido.Headers.Add("Access-Control-Request-Headers", "content-type");

        var resposta = await client.SendAsync(pedido);

        Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);
        Assert.Equal("http://localhost:5173", resposta.Headers.GetValues("Access-Control-Allow-Origin").Single());
    }
}
