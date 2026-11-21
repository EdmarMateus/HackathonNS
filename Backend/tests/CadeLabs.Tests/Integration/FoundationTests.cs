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
    public async Task ProductionWithoutDatabaseStartsVolatileDemoAndAllowsEndpointFlow()
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?> { ["ConnectionStrings:DefaultConnection"] = null }));
        });
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/health")).StatusCode);
        var readiness = await client.GetAsync("/api/v1/ready");
        Assert.Equal(HttpStatusCode.OK, readiness.StatusCode);
        var readinessBody = JsonDocument.Parse(await readiness.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal("in-memory-demo", readinessBody.GetProperty("storage").GetString());
        Assert.False(readinessBody.GetProperty("persistent").GetBoolean());
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/swagger/v1/swagger.json")).StatusCode);

        var post = await client.PostAsJsonAsync("/api/v1/autenticacao/registar-agricultor", new
        {
            nome = "Dalton Demo",
            telefone = "923456789",
            email = "dalton-demo@example.test",
            senha = "senha-demo-com-10"
        });
        Assert.Equal(HttpStatusCode.Created, post.StatusCode);

        var login = await client.PostAsJsonAsync("/api/v1/autenticacao/entrar", new
        {
            email = "dalton-demo@example.test",
            senha = "senha-demo-com-10"
        });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var loginBody = JsonDocument.Parse(await login.Content.ReadAsStringAsync()).RootElement;
        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue(
            "Bearer", loginBody.GetProperty("token").GetString());
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/catalogo")).StatusCode);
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
                    "Host=127.0.0.1;Port=1;Database=unavailable;Username=test;Password=test;Timeout=1",
                    ["Authentication:Jwt:Key"] = TestJwt.Key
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
                    "Host=127.0.0.1;Port=1;Database=unavailable;Username=test;Password=do-not-expose;Timeout=1",
                    ["Authentication:Jwt:Key"] = TestJwt.Key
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
    public async Task OpenApiExposeAsRotasDoContratoFrontend()
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?> { ["Authentication:Jwt:Key"] = TestJwt.Key })));
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync("/swagger/v1/swagger.json"));
        var paths = document.RootElement.GetProperty("paths");
        var expected = new[]
        {
            "/api/v1/autenticacao/entrar", "/api/v1/autenticacao/registar-agricultor", "/api/v1/autenticacao/eu", "/api/v1/catalogo",
            "/api/v1/agricultores/eu", "/api/v1/agricultores", "/api/v1/parcelas", "/api/v1/parcelas/{id}",
            "/api/v1/campanhas", "/api/v1/campanhas/{id}", "/api/v1/produtos", "/api/v1/produtos/{id}",
            "/api/v1/produtos/{id}/regras", "/api/v1/produtos/{id}/aprovar", "/api/v1/produtos/{id}/retirar",
            "/api/v1/simulacoes", "/api/v1/simulacoes/{id}", "/api/v1/simulacoes/{id}/aceitar", "/api/v1/simulacoes/{id}/pagar-premio",
            "/api/v1/apolices", "/api/v1/apolices/{id}", "/api/v1/apolices/{id}/documento", "/api/v1/apolices/{id}/indicador",
            "/api/v1/fornecedores", "/api/v1/observacoes/importar", "/api/v1/observacoes/sincronizar", "/api/v1/observacoes",
            "/api/v1/observacoes/qualidade", "/api/v1/observacoes/comparacao", "/api/v1/avaliacoes", "/api/v1/avaliacoes/fechar-janelas",
            "/api/v1/sinistros", "/api/v1/sinistros/{id}", "/api/v1/sinistros/{id}/evidencia", "/api/v1/analise/fila",
            "/api/v1/analise/{sinistroId}/decisao", "/api/v1/pagamentos", "/api/v1/pagamentos/webhook",
            "/api/v1/notificacoes", "/api/v1/notificacoes/{id}/lida", "/api/v1/painel/resumo", "/api/v1/painel/alertas",
            "/api/v1/auditoria", "/api/v1/relatorios/risco-de-base", "/api/v1/demo/cenarios", "/api/v1/demo/reiniciar"
        };
        foreach (var path in expected) Assert.True(paths.TryGetProperty(path, out _), $"Missing API contract path {path}");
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
