using System.Net;
using System.Text.Json;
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
        Assert.True(openApi.RootElement.GetProperty("paths").GetProperty("/api/v1/farmers")
            .GetProperty("post").GetProperty("responses").TryGetProperty("201", out _));
    }
}
