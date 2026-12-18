using System.Net;
using System.Text.Json;
using CadeLabs.Api.Infra;
using CadeLabs.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CadeLabs.Tests;

/// <summary>
/// Arranque como na Render (migrações e seed em segundo plano), mas com a base inalcançável: 127.0.0.1:1 recusa logo a
/// ligação, sem rede. /health tem de responder 200 já; /health/ready e a API dizem 503 sem esperar pela base.
/// </summary>
public class SemBaseApiFactory : WebApplicationFactory<Program>
{
    public const string SemBase = "Host=127.0.0.1;Port=1;Database=nenhuma;Username=x;Password=x;Timeout=2;Command Timeout=2";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", SemBase);
        builder.UseSetting("Database:ApplyMigrationsOnStartup", "true");
        builder.UseSetting("Database:ArranqueEmSegundoPlano", "true");
        builder.UseSetting("Trabalhos:WorkerActivo", "true");
        builder.UseSetting("Logging:Formato", "simples");
        builder.UseSetting("Logging:LogLevel:Default", "Critical");
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<DbContextOptions>();
            services.AddDbContext<AppDbContext>(o => o.UseNpgsql(SemBase));
        });
    }
}

public class SaudeArranqueTests(SemBaseApiFactory factory) : IClassFixture<SemBaseApiFactory>
{
    [Fact]
    public async Task Health_Responde200SemBase_SemAutenticacaoNemEspera()
    {
        var http = factory.CreateClient();
        for (var i = 0; i < 20; i++) // também prova que /health não passa pela limitação de pedidos
        {
            var r = await http.GetAsync("/health");
            Assert.Equal(HttpStatusCode.OK, r.StatusCode);
            Assert.Equal("ok", JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement.GetProperty("status").GetString());
        }
        // Respondeu sem a base: o arranque (migrações, seed) continua por acabar, por isso /health não esperou por ele.
        Assert.False(factory.Services.GetRequiredService<EstadoArranque>().Concluido);

        var head = await http.SendAsync(new HttpRequestMessage(HttpMethod.Head, "/health"));
        Assert.Equal(HttpStatusCode.OK, head.StatusCode);
    }

    [Fact]
    public async Task Ready_E_Api_Dao503EnquantoABaseNaoArranca()
    {
        var http = factory.CreateClient();
        var pronto = await http.GetAsync("/health/ready");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, pronto.StatusCode);
        Assert.Equal("not-ready", JsonDocument.Parse(await pronto.Content.ReadAsStringAsync()).RootElement.GetProperty("status").GetString());

        var api = await http.GetAsync("/api/v1/catalogos/provincias");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, api.StatusCode);
        Assert.NotNull(api.Headers.RetryAfter);
    }
}
