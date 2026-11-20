using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CadeLabs.Application.Dtos;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Exceptions;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Infrastructure;
using CadeLabs.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CadeLabs.Tests.Integration;

public sealed class PostgresFactAttribute : FactAttribute
{
    public PostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("CADELABS_TEST_CONNECTION")))
            Skip = "Define CADELABS_TEST_CONNECTION for a dedicated PostgreSQL/PostGIS test database.";
    }
}

public sealed class AgricultorTests
{
    [Theory]
    [InlineData("", "923123456", null)]
    [InlineData("A", "923123456", null)]
    [InlineData("Test Farmer", "abc1234", null)]
    [InlineData("Test Farmer", "923123456", "invalid-email")]
    [InlineData("Test Farmer", "12+3456789", null)]
    public void RejeitaContactosInvalidos(string name, string phone, string? email) =>
        Assert.Throws<ViolacaoDeInvarianteException>(() => new Agricultor(name, phone, email));

    [PostgresFact]
    public async Task FluxoHttpDeAgricultorPersisteERetornaProblemDetails()
    {
        using var factory = CreateFactory();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/v1/agricultores", new CriarAgricultorPedido("  Test Farmer  ", "+244 923123456", null));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var agricultor = (await response.Content.ReadFromJsonAsync<AgricultorResposta>())!;
        try
        {
            Assert.Equal("Test Farmer", agricultor.Nome);
            Assert.Equal(TimeSpan.Zero, agricultor.CriadoEm.Offset);
            Assert.NotNull(response.Headers.Location);
            Assert.Equal(agricultor, await client.GetFromJsonAsync<AgricultorResposta>(response.Headers.Location));
            Assert.Contains((await client.GetFromJsonAsync<AgricultorResposta[]>("/api/v1/agricultores?limit=100"))!, x => x.Id == agricultor.Id);
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/agricultores/{Guid.NewGuid()}")).StatusCode);
            var invalid = await client.PostAsJsonAsync("/api/v1/agricultores", new CriarAgricultorPedido("", "bad", null));
            Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
            Assert.Equal("application/problem+json", invalid.Content.Headers.ContentType?.MediaType);
            Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/v1/agricultores?limit=101")).StatusCode);
            var missingFields = await client.PostAsJsonAsync("/api/v1/agricultores", new { });
            Assert.Equal(HttpStatusCode.BadRequest, missingFields.StatusCode);
            using var problem = JsonDocument.Parse(await missingFields.Content.ReadAsStringAsync());
            Assert.Equal(missingFields.Headers.GetValues("X-Correlation-ID").Single(), problem.RootElement.GetProperty("correlationId").GetString());

            var actualizacao = await client.PutAsJsonAsync($"/api/v1/agricultores/{agricultor.Id}",
                new ActualizarAgricultorPedido("Dalton da Gama", "932802580", "dalton@example.test"));
            Assert.Equal(HttpStatusCode.OK, actualizacao.StatusCode);
            var actualizado = (await actualizacao.Content.ReadFromJsonAsync<AgricultorResposta>())!;
            Assert.Equal("Dalton da Gama", actualizado.Nome);
            Assert.Equal("dalton@example.test", actualizado.Email);

            var eliminado = await client.DeleteAsync($"/api/v1/agricultores/{agricultor.Id}");
            Assert.Equal(HttpStatusCode.NoContent, eliminado.StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/agricultores/{agricultor.Id}")).StatusCode);
        }
        finally
        {
            await db.Set<Agricultor>().Where(x => x.Id == agricultor.Id).ExecuteDeleteAsync();
        }
    }

    [PostgresFact]
    public async Task RepositorioPersisteEntreEscopos()
    {
        using var factory = CreateFactory();
        var agricultor = new Agricultor("Repository Test", "923123456", "farmer@example.test");
        using (var scope = factory.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
            await scope.ServiceProvider.GetRequiredService<IAgricultorRepository>().AdicionarAsync(agricultor, default);
        }
        using var readScope = factory.Services.CreateScope();
        var db = readScope.ServiceProvider.GetRequiredService<AppDbContext>();
        try
        {
            var saved = await readScope.ServiceProvider.GetRequiredService<IAgricultorRepository>().ObterAsync(agricultor.Id, default);
            Assert.NotNull(saved);
            Assert.Equal(agricultor.Email, saved.Email);
            Assert.Equal(agricultor.CriadoEm.ToUnixTimeMilliseconds(), saved.CriadoEm.ToUnixTimeMilliseconds());
        }
        finally { await db.Set<Agricultor>().Where(x => x.Id == agricultor.Id).ExecuteDeleteAsync(); }
    }

    private static WebApplicationFactory<Program> CreateFactory() => new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = Environment.GetEnvironmentVariable("CADELABS_TEST_CONNECTION")
        }));
    });
}
