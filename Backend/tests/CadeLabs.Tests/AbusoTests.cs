using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Seguranca;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CadeLabs.Tests;

/// <summary>P13b, bloco 3: regra do bloqueio crescente.</summary>
public class AbusoRegrasTests
{
    [Theory]
    [InlineData(0, null)]
    [InlineData(1, null)]
    [InlineData(4, null)]
    [InlineData(5, 1)]
    [InlineData(6, null)]
    [InlineData(10, 5)]
    [InlineData(15, 15)]
    [InlineData(20, 15)]
    public void Bloqueio_1_5_15Minutos(int falhas, int? minutos) =>
        Assert.Equal(minutos is null ? null : TimeSpan.FromMinutes(minutos.Value), RegraBloqueio.Duracao(falhas, new OpcoesProteccaoEntrada()));
}

/// <summary>Relógio que os testes avançam à mão.</summary>
public class RelogioAjustavel : IClock
{
    public DateTime AgoraUtc { get; set; } = new(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc);
    public DateOnly Hoje => DateOnly.FromDateTime(AgoraUtc.AddHours(1));
    public DateOnly ParaDataLuanda(DateTime utc) => DateOnly.FromDateTime(utc.AddHours(1));
    public DateTime ParaUtc(DateOnly data, TimeOnly hora) => DateTime.SpecifyKind(data.ToDateTime(hora).AddHours(-1), DateTimeKind.Utc);
}

public class ApiFactoryAbuso : ApiFactory
{
    public RelogioAjustavel Relogio { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("Autenticacao:Proteccao:PedidosPorContaPorMinuto", "1000");
        builder.ConfigureTestServices(s =>
        {
            s.RemoveAll<IClock>();
            s.AddSingleton<IClock>(Relogio);
        });
    }
}

/// <summary>P13b, bloco 3: bloqueio por falhas e limite por conta, pela API.</summary>
public class AbusoEndpointTests : IAsyncLifetime
{
    private const string PalavraPasse = ContasEndpointTests.PalavraPasse;
    private readonly ApiFactoryAbuso _factory = new();

    public async Task InitializeAsync() => await _factory.SemearAsync();
    public async Task DisposeAsync() => await _factory.DisposeAsync();

    private async Task<Utilizador> CriarContaAsync(string email)
    {
        using var s = _factory.Services.CreateScope();
        var db = s.ServiceProvider.GetRequiredService<AppDbContext>();
        var u = new Utilizador
        {
            Email = email, NomeCompleto = "Operador de teste", Perfil = PerfilUtilizador.Operador, Estado = EstadoUtilizador.Activo,
            PasswordHash = HashPalavraPasse.Gerar(PalavraPasse, 1000)
        };
        db.Utilizadores.Add(u);
        await db.SaveChangesAsync();
        return u;
    }

    private async Task<Utilizador> LerAsync(Guid id)
    {
        using var s = _factory.Services.CreateScope();
        return await s.ServiceProvider.GetRequiredService<AppDbContext>().Utilizadores.AsNoTracking().SingleAsync(u => u.Id == id);
    }

    private Task<HttpResponseMessage> EntrarAsync(string email, string palavraPasse) =>
        _factory.CreateClient().PostAsJsonAsync("/api/v1/auth/entrar", new { email, palavraPasse });

    private static async Task<string?> CodigoAsync(HttpResponseMessage r) =>
        JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement.TryGetProperty("codigo", out var c) ? c.GetString() : null;

    [Fact]
    public async Task CincoFalhas_BloqueiaUmMinuto_EDepoisCincoEQuinze()
    {
        var u = await CriarContaAsync("op@nossa.ao");
        for (var i = 0; i < 5; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await EntrarAsync("op@nossa.ao", "errada-errada-1")).StatusCode);

        // Bloqueada: nem a palavra-passe certa entra, com Retry-After.
        var bloqueada = await EntrarAsync("op@nossa.ao", PalavraPasse);
        Assert.Equal(HttpStatusCode.TooManyRequests, bloqueada.StatusCode);
        Assert.Equal("CONTA_BLOQUEADA_TEMPORARIAMENTE", await CodigoAsync(bloqueada));
        Assert.Equal(TimeSpan.FromSeconds(60), bloqueada.Headers.RetryAfter!.Delta);
        var lido = await LerAsync(u.Id);
        Assert.Equal(5, lido.TentativasFalhadas);
        Assert.Equal(_factory.Relogio.AgoraUtc.AddMinutes(1), lido.BloqueadoAte);

        _factory.Relogio.AgoraUtc = _factory.Relogio.AgoraUtc.AddMinutes(2);
        for (var i = 0; i < 5; i++)
            await EntrarAsync("op@nossa.ao", "errada-errada-1");
        Assert.Equal(_factory.Relogio.AgoraUtc.AddMinutes(5), (await LerAsync(u.Id)).BloqueadoAte);

        _factory.Relogio.AgoraUtc = _factory.Relogio.AgoraUtc.AddMinutes(6);
        for (var i = 0; i < 5; i++)
            await EntrarAsync("op@nossa.ao", "errada-errada-1");
        Assert.Equal(_factory.Relogio.AgoraUtc.AddMinutes(15), (await LerAsync(u.Id)).BloqueadoAte);

        // Passado o bloqueio, a entrada certa limpa o contador.
        _factory.Relogio.AgoraUtc = _factory.Relogio.AgoraUtc.AddMinutes(16);
        Assert.Equal(HttpStatusCode.OK, (await EntrarAsync("op@nossa.ao", PalavraPasse)).StatusCode);
        var limpo = await LerAsync(u.Id);
        Assert.Equal(0, limpo.TentativasFalhadas);
        Assert.Null(limpo.BloqueadoAte);
    }

    [Fact]
    public async Task EmailSemConta_ComportaSeIgual()
    {
        for (var i = 0; i < 5; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await EntrarAsync("ninguem@nossa.ao", "errada-errada-1")).StatusCode);
        var r = await EntrarAsync("ninguem@nossa.ao", "errada-errada-1");
        Assert.Equal(HttpStatusCode.TooManyRequests, r.StatusCode);
        Assert.Equal("CONTA_BLOQUEADA_TEMPORARIAMENTE", await CodigoAsync(r));
    }

    [Fact]
    public async Task FalhasNaoSeguidas_NaoBloqueiam()
    {
        var u = await CriarContaAsync("op@nossa.ao");
        for (var i = 0; i < 4; i++) await EntrarAsync("op@nossa.ao", "errada-errada-1");
        Assert.Equal(HttpStatusCode.OK, (await EntrarAsync("op@nossa.ao", PalavraPasse)).StatusCode);
        for (var i = 0; i < 4; i++) await EntrarAsync("op@nossa.ao", "errada-errada-1");
        Assert.Equal(HttpStatusCode.OK, (await EntrarAsync("op@nossa.ao", PalavraPasse)).StatusCode);
        Assert.Null((await LerAsync(u.Id)).BloqueadoAte);
    }
}

/// <summary>Limite por conta (email), seja qual for o resultado.</summary>
public class LimitePorContaTests : IAsyncLifetime
{
    private sealed class Factory : ApiFactory
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.UseSetting("Autenticacao:Proteccao:PedidosPorContaPorMinuto", "3");
        }
    }

    private readonly Factory _factory = new();
    public Task InitializeAsync() => Task.CompletedTask;
    public async Task DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task QuartoPedidoNoMesmoMinuto_429_OutraContaNao()
    {
        var http = _factory.CreateClient();
        for (var i = 0; i < 3; i++)
            Assert.Equal(HttpStatusCode.Unauthorized,
                (await http.PostAsJsonAsync("/api/v1/auth/entrar", new { email = "a@nossa.ao", palavraPasse = "x" })).StatusCode);
        var r = await http.PostAsJsonAsync("/api/v1/auth/entrar", new { email = "a@nossa.ao", palavraPasse = "x" });
        Assert.Equal(HttpStatusCode.TooManyRequests, r.StatusCode);
        Assert.Contains("LIMITE_PEDIDOS", await r.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await http.PostAsJsonAsync("/api/v1/auth/entrar", new { email = "b@nossa.ao", palavraPasse = "x" })).StatusCode);

        for (var i = 0; i < 3; i++)
            await http.PostAsJsonAsync("/api/v1/auth/registar", new { email = "c@nossa.ao", nomeCompleto = "C", palavraPasse = "x", nif = "N1" });
        Assert.Equal(HttpStatusCode.TooManyRequests,
            (await http.PostAsJsonAsync("/api/v1/auth/registar", new { email = "c@nossa.ao", nomeCompleto = "C", palavraPasse = "x", nif = "N1" })).StatusCode);
    }
}

/// <summary>Atrás do proxy o IP vem de X-Forwarded-For: o limite por IP separa clientes e a sessão guarda o IP real.</summary>
public class ProxyReversoTests : IAsyncLifetime
{
    private sealed class Factory : ApiFactory
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.UseSetting("Autenticacao:PedidosPublicosPorMinuto", "2");
        }
    }

    private readonly Factory _factory = new();
    public Task InitializeAsync() => Task.CompletedTask;
    public async Task DisposeAsync() => await _factory.DisposeAsync();

    private async Task<HttpResponseMessage> EntrarDeAsync(string ip, string email, string palavraPasse = "errada-errada-1")
    {
        var pedido = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/entrar") { Content = JsonContent.Create(new { email, palavraPasse }) };
        pedido.Headers.Add("X-Forwarded-For", ip);
        return await _factory.CreateClient().SendAsync(pedido);
    }

    [Fact]
    public async Task LimitePorIp_UsaOIpDoCabecalho()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await EntrarDeAsync("203.0.113.1", "a@nossa.ao")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await EntrarDeAsync("203.0.113.1", "b@nossa.ao")).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await EntrarDeAsync("203.0.113.1", "c@nossa.ao")).StatusCode);
        // Outro cliente atrás do mesmo proxy não é apanhado pelo limite do primeiro.
        Assert.Equal(HttpStatusCode.Unauthorized, (await EntrarDeAsync("198.51.100.9", "d@nossa.ao")).StatusCode);
    }

    [Fact]
    public async Task Sessao_GuardaOIpReal()
    {
        using (var s = _factory.Services.CreateScope())
        {
            var db = s.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Utilizadores.Add(new Utilizador
            {
                Email = "op@nossa.ao", NomeCompleto = "Operador", Perfil = PerfilUtilizador.Operador, Estado = EstadoUtilizador.Activo,
                PasswordHash = HashPalavraPasse.Gerar(ContasEndpointTests.PalavraPasse, 1000)
            });
            await db.SaveChangesAsync();
        }
        Assert.Equal(HttpStatusCode.OK, (await EntrarDeAsync("203.0.113.77", "op@nossa.ao", ContasEndpointTests.PalavraPasse)).StatusCode);
        using var scope = _factory.Services.CreateScope();
        Assert.Equal("203.0.113.77", await scope.ServiceProvider.GetRequiredService<AppDbContext>().SessoesUtilizador.Select(x => x.Ip).SingleAsync());
    }
}
