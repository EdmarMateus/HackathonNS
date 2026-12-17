using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using CadeLabs.Api.Middlewares;
using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Seguranca;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CadeLabs.Tests;

/// <summary>Regras puras do P13: perfis, matriz de políticas, chave de assinatura, pedido de token e âmbito do Cliente.</summary>
public class SegurancaRegrasTests
{
    [Theory]
    [InlineData("Cliente", PerfilUtilizador.Cliente)]
    [InlineData(" gestor ", PerfilUtilizador.Gestor)]
    [InlineData("OPERADOR", PerfilUtilizador.Operador)]
    [InlineData("Inspector", PerfilUtilizador.Inspector)]
    [InlineData("Agricultor", PerfilUtilizador.Cliente)]          // nome anterior ao P13
    [InlineData("FuncionarioNossa", PerfilUtilizador.Gestor)]     // nome anterior ao P13
    public void Interpretar_AceitaNomesActuaisEAntigos(string texto, PerfilUtilizador esperado) =>
        Assert.Equal(esperado, PerfisAcesso.Interpretar(texto));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("2")]
    [InlineData("Sistema")]
    [InlineData("Admin")]
    public void Interpretar_RecusaNumerosEDesconhecidos(string? texto) => Assert.Null(PerfisAcesso.Interpretar(texto));

    [Theory]
    [InlineData(PerfilUtilizador.Cliente, PerfilActor.Agricultor)]
    [InlineData(PerfilUtilizador.Gestor, PerfilActor.Gestor)]
    [InlineData(PerfilUtilizador.Operador, PerfilActor.Operador)]
    [InlineData(PerfilUtilizador.Inspector, PerfilActor.Inspector)]
    public void ParaActor_RegistaOPerfilCerto(PerfilUtilizador perfil, PerfilActor esperado) =>
        Assert.Equal(esperado, PerfisAcesso.ParaActor(perfil));

    [Fact]
    public void Matriz_PoliticasDoP1eEPerfisPorRegra()
    {
        Assert.Equal([PerfilUtilizador.Gestor, PerfilUtilizador.Operador], Politicas.Matriz[Politicas.PodeCarregarDados]);
        Assert.Equal([PerfilUtilizador.Gestor], Politicas.Matriz[Politicas.PodeHomologar]);
        Assert.Equal([PerfilUtilizador.Gestor], Politicas.Matriz[Politicas.PodeConfigurar]);
        Assert.Equal([PerfilUtilizador.Operador], Politicas.Matriz[Politicas.PodeDecidir]);
        Assert.DoesNotContain(PerfilUtilizador.Cliente, Politicas.Matriz[Politicas.PodeVerCarteira]);
        // O Inspector só vê as missões.
        // T3: o Inspector só entra nas políticas das missões.
        Assert.All(Politicas.Matriz.Where(m => m.Key is not (Politicas.PodeVerMissoes or Politicas.PodeExecutarMissoes)),
            m => Assert.DoesNotContain(PerfilUtilizador.Inspector, m.Value));
    }

    [Theory]
    [InlineData("Development", true)]
    [InlineData("Testing", true)]
    [InlineData("Production", false)]
    [InlineData("Staging", false)]
    public void ModoDemo_SoEmDesenvolvimentoETestes(string ambiente, bool esperado) =>
        Assert.Equal(esperado, ModoDemo.Permitido(ambiente));

    [Theory]
    [InlineData("uma-chave-configurada-com-mais-de-32-bytes!!", true, OrigemChaveAssinatura.Configuracao)]
    [InlineData("uma-chave-configurada-com-mais-de-32-bytes!!", false, OrigemChaveAssinatura.Configuracao)]
    [InlineData(null, true, OrigemChaveAssinatura.Efemera)]
    [InlineData("  ", true, OrigemChaveAssinatura.Efemera)]
    [InlineData(null, false, OrigemChaveAssinatura.BaseDados)]
    public void ChaveAssinatura_DecideAOrigem(string? configurada, bool desenvolvimento, OrigemChaveAssinatura esperada) =>
        Assert.Equal(esperada, ChaveAssinatura.Decidir(configurada, desenvolvimento));

    [Fact]
    public void ChaveAssinatura_RecusaCurtaELeBase64()
    {
        Assert.Throws<InvalidOperationException>(() => ChaveAssinatura.Ler("curta"));
        var bytes = Enumerable.Range(0, 32).Select(i => (byte)i).ToArray();
        Assert.Equal(bytes, ChaveAssinatura.Ler("base64:" + Convert.ToBase64String(bytes)));
        Assert.Equal(ChaveAssinatura.BytesGerados, ChaveAssinatura.Gerar().Length);
        Assert.NotEqual(ChaveAssinatura.Gerar(), ChaveAssinatura.Gerar());
    }

    [Fact]
    public void PedidoToken_ClienteExigeAgricultorEOsOutrosNao()
    {
        ValidacaoPedidoToken.Validar(new PedidoTokenRequest("ana", PerfilUtilizador.Cliente, Guid.NewGuid(), null));
        ValidacaoPedidoToken.Validar(new PedidoTokenRequest("rui", PerfilUtilizador.Operador, null, null));
        var e1 = Assert.Throws<ValidacaoException>(() => ValidacaoPedidoToken.Validar(new PedidoTokenRequest("ana", PerfilUtilizador.Cliente, null, null)));
        Assert.Contains("agricultorId", e1.Erros.Keys);
        var e2 = Assert.Throws<ValidacaoException>(() => ValidacaoPedidoToken.Validar(new PedidoTokenRequest("rui", PerfilUtilizador.Gestor, Guid.NewGuid(), null)));
        Assert.Contains("agricultorId", e2.Erros.Keys);
        var e3 = Assert.Throws<ValidacaoException>(() => ValidacaoPedidoToken.Validar(new PedidoTokenRequest(" ", (PerfilUtilizador)99, null, null)));
        Assert.Contains("utilizador", e3.Erros.Keys);
        Assert.Contains("perfil", e3.Erros.Keys);
    }

    [Fact]
    public void EscopoCliente_SoOsSeusDados()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var clienteA = new ActorContext { Perfil = PerfilActor.Agricultor, AgricultorId = a };
        Assert.True(EscopoCliente.PodeVer(clienteA, a));
        Assert.False(EscopoCliente.PodeVer(clienteA, b));
        Assert.False(EscopoCliente.PodeVer(new ActorContext { Perfil = PerfilActor.Agricultor }, a));
        Assert.True(EscopoCliente.PodeVer(new ActorContext { Perfil = PerfilActor.Gestor }, b));
        Assert.Throws<NotFoundException>(() => EscopoCliente.ExigirDono(clienteA, b, "Apólice"));
    }

    [Fact]
    public void ActorMiddleware_ActorVemDasClaims()
    {
        var ag = Guid.NewGuid();
        var principal = new System.Security.Claims.ClaimsPrincipal(Identidades.Criar("local:ana", PerfilUtilizador.Cliente, "Ana", ag, "teste"));
        var actor = new ActorContext();
        ActorMiddleware.Preencher(actor, principal);
        Assert.Equal(PerfilActor.Agricultor, actor.Perfil);
        Assert.Equal("Ana", actor.Nome);
        Assert.Equal("local:ana", actor.Sub);
        Assert.Equal(ag, actor.AgricultorId);

        var anonimo = new ActorContext();
        ActorMiddleware.Preencher(anonimo, new System.Security.Claims.ClaimsPrincipal());
        Assert.Equal(PerfilActor.Sistema, anonimo.Perfil);
    }

    /// <summary>Cada acção tem política nomeada (da matriz), [Authorize] explícito (qualquer autenticado) ou [AllowAnonymous].</summary>
    [Fact]
    public void TodosOsEndpoints_TemPoliticaDaMatrizOuSaoPublicos()
    {
        var accoes = typeof(Program).Assembly.GetTypes()
            .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract)
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(m => (t, m)))
            .Where(x => x.m.GetCustomAttributes<Microsoft.AspNetCore.Mvc.Routing.HttpMethodAttribute>().Any())
            .ToList();
        Assert.NotEmpty(accoes);
        var semPolitica = new List<string>();
        foreach (var (t, m) in accoes)
        {
            if (t.GetCustomAttribute<AllowAnonymousAttribute>() is not null || m.GetCustomAttribute<AllowAnonymousAttribute>() is not null)
                continue;
            var autorizacoes = t.GetCustomAttributes<AuthorizeAttribute>().Concat(m.GetCustomAttributes<AuthorizeAttribute>()).ToList();
            var politicas = autorizacoes.Select(a => a.Policy).Where(p => p is not null).ToList();
            if (autorizacoes.Count == 0) semPolitica.Add($"{t.Name}.{m.Name}");
            Assert.All(politicas, p => Assert.True(Politicas.Matriz.ContainsKey(p!), $"{t.Name}.{m.Name}: política {p} fora da matriz"));
        }
        Assert.Empty(semPolitica);
    }
}

/// <summary>Pipeline completa (Testing): 401 sem token, 403 com perfil errado, tokens do emissor local e X-Demo-Perfil.</summary>
public class SegurancaEndpointTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private readonly ApiFactory _factory = new();

    public async Task InitializeAsync() => await _factory.SemearAsync();
    public async Task DisposeAsync() => await _factory.DisposeAsync();

    private async Task<HttpClient> ComTokenAsync(PerfilUtilizador perfil, Guid? agricultorId = null)
    {
        var http = _factory.CreateClient();
        var r = await http.PostAsJsonAsync("/api/v1/auth/token", new PedidoTokenRequest($"teste-{perfil}", perfil, agricultorId, null), Json);
        r.EnsureSuccessStatusCode();
        var token = (await r.Content.ReadFromJsonAsync<TokenResponse>(Json))!;
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
        return http;
    }

    private static async Task<string?> CodigoAsync(HttpResponseMessage r) =>
        JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement.TryGetProperty("codigo", out var c) ? c.GetString() : null;

    public static TheoryData<string, string> Protegidos => new()
    {
        { "GET", "/api/v1/apolices" },
        { "GET", "/api/v1/auditoria" },
        { "GET", "/api/v1/painel/resumo" },
        { "POST", $"/api/v1/indemnizacoes/{Guid.Empty}/autorizar" },
        { "PUT", $"/api/v1/fontes/{Guid.Empty}/estado" },
        { "POST", "/api/v1/observacoes/importar" },
        { "POST", "/api/v1/ficheiros-dados" },
        { "GET", "/api/v1/trabalhos" },
        { "POST", "/api/v1/demo/carteira" }
    };

    [Theory]
    [MemberData(nameof(Protegidos))]
    public async Task SemToken_401(string metodo, string url)
    {
        var r = await _factory.CreateClient().SendAsync(new HttpRequestMessage(new HttpMethod(metodo), url));
        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
        Assert.Equal("NAO_AUTENTICADO", await CodigoAsync(r));
    }

    [Fact]
    public async Task TokenInvalido_401()
    {
        var http = _factory.CreateClient();
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "abc.def.ghi");
        Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync("/api/v1/auditoria")).StatusCode);
    }

    [Theory]
    [InlineData(PerfilUtilizador.Cliente, "GET", "/api/v1/auditoria")]               // PodeVerCarteira
    [InlineData(PerfilUtilizador.Inspector, "GET", "/api/v1/apolices")]              // PodeVerDadosProprios
    [InlineData(PerfilUtilizador.Gestor, "POST", "/api/v1/indemnizacoes/00000000-0000-0000-0000-000000000001/autorizar")] // PodeDecidir
    [InlineData(PerfilUtilizador.Operador, "PUT", "/api/v1/fontes/00000000-0000-0000-0000-000000000001/estado")]         // PodeHomologar
    [InlineData(PerfilUtilizador.Operador, "POST", "/api/v1/demo/carteira")]          // PodeConfigurar
    [InlineData(PerfilUtilizador.Cliente, "POST", "/api/v1/observacoes/importar")]   // PodeCarregarDados
    public async Task PerfilErrado_403(PerfilUtilizador perfil, string metodo, string url)
    {
        var http = await ComTokenAsync(perfil, perfil == PerfilUtilizador.Cliente ? Guid.NewGuid() : null);
        var r = await http.SendAsync(new HttpRequestMessage(new HttpMethod(metodo), url));
        Assert.Equal(HttpStatusCode.Forbidden, r.StatusCode);
        Assert.Equal("SEM_PERMISSAO", await CodigoAsync(r));
    }

    [Fact]
    public async Task PerfilCerto_PassaAAutorizacao()
    {
        Assert.Equal(HttpStatusCode.OK, (await (await ComTokenAsync(PerfilUtilizador.Gestor)).GetAsync("/api/v1/auditoria")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await (await ComTokenAsync(PerfilUtilizador.Operador)).GetAsync("/api/v1/trabalhos")).StatusCode);
    }

    [Fact]
    public async Task Publicos_SemToken()
    {
        var http = _factory.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/health")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/api/v1/perfilactor")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/api/v1/catalogos/provincias")).StatusCode);
    }

    [Fact]
    public async Task CabecalhoDemo_FuncionaEmTestes()
    {
        var http = _factory.CreateClient();
        http.DefaultRequestHeaders.Add("X-Demo-Perfil", "Gestor");
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/api/v1/auditoria")).StatusCode);
    }

    /// <summary>Agricultor → fazenda → parcela → apólice, directamente na BD em memória.</summary>
    private async Task<(Guid Apolice, Guid Agricultor)> SemearApoliceAsync(string sufixo)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var agricultor = new CadeLabs.Domain.Entities.Agricultor { Nome = $"Cliente {sufixo}", Email = $"{sufixo}@teste.ao", Nif = $"NIF{sufixo}" };
        var fazenda = new CadeLabs.Domain.Entities.Fazenda
        {
            Nome = $"Fazenda {sufixo}", AgricultorId = agricultor.Id, AreaHectares = 1,
            Localizacao = new CadeLabs.Domain.ValueObjects.Localizacao { Provincia = Provincia.Huila, Municipio = "Lubango" }
        };
        var parcela = new CadeLabs.Domain.Entities.Parcela { Nome = $"Parcela {sufixo}", FazendaId = fazenda.Id, AreaHectares = 1, Cultura = Cultura.Milho };
        var apolice = new CadeLabs.Domain.Entities.Apolice { Numero = $"AP-{sufixo}", ParcelaId = parcela.Id, Estado = EstadoApolice.Activa };
        db.AddRange(agricultor, fazenda, parcela, apolice);
        await db.SaveChangesAsync();
        return (apolice.Id, agricultor.Id);
    }

    [Fact]
    public async Task ClienteA_NaoVeAApoliceDoClienteB()
    {
        var gestor = _factory.CreateClient();
        gestor.DefaultRequestHeaders.Add("X-Demo-Perfil", "Gestor");
        var a = await SemearApoliceAsync("A");
        var b = await SemearApoliceAsync("B");

        var clienteA = await ComTokenAsync(PerfilUtilizador.Cliente, a.Agricultor);
        Assert.Equal(HttpStatusCode.OK, (await clienteA.GetAsync($"/api/v1/apolices/{a.Apolice}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await clienteA.GetAsync($"/api/v1/apolices/{b.Apolice}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await clienteA.GetAsync($"/api/v1/apolices/{b.Apolice}/explicacao")).StatusCode);
        var lista = await clienteA.GetFromJsonAsync<List<ApoliceResponse>>("/api/v1/apolices", Json);
        Assert.Contains(lista!, x => x.Id == a.Apolice);
        Assert.DoesNotContain(lista!, x => x.Id == b.Apolice);
        // O Gestor vê as duas.
        Assert.Equal(HttpStatusCode.OK, (await gestor.GetAsync($"/api/v1/apolices/{b.Apolice}")).StatusCode);
    }

    [Fact]
    public async Task Cliente_SoListaOsSeus_E403ParaOutroAgricultor()
    {
        var a = Guid.NewGuid();
        var http = await ComTokenAsync(PerfilUtilizador.Cliente, a);
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/api/v1/apolices")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync($"/api/v1/apolices?agricultorId={a}")).StatusCode);
        var r = await http.GetAsync($"/api/v1/apolices?agricultorId={Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.Forbidden, r.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await http.GetAsync($"/api/v1/notificacoes?agricultorId={Guid.NewGuid()}")).StatusCode);
    }
}

/// <summary>Produção: X-Demo-Perfil desligado, emissor local desligado, chave gerada e guardada na BD.</summary>
public class SegurancaProducaoTests : IAsyncLifetime
{
    private sealed class ApiFactoryProducao : ApiFactory
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.UseEnvironment("Production");
        }
    }

    private readonly ApiFactoryProducao _factory = new();

    public Task InitializeAsync() => Task.CompletedTask;
    public async Task DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task CabecalhoDemo_IgnoradoEmProducao()
    {
        var http = _factory.CreateClient();
        http.DefaultRequestHeaders.Add("X-Demo-Perfil", "Gestor");
        Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync("/api/v1/auditoria")).StatusCode);
    }

    [Fact]
    public async Task EmissorLocal_DesligadoEmProducao()
    {
        var r = await _factory.CreateClient().PostAsJsonAsync("/api/v1/auth/token",
            new { utilizador = "x", perfil = "Gestor" });
        Assert.Equal(HttpStatusCode.Forbidden, r.StatusCode);
    }

    [Fact]
    public async Task ChaveSemConfiguracao_GeradaEGuardadaNaBaseDeDados()
    {
        _ = _factory.CreateClient(); // arranca o host (e o inicializador da chave)
        Assert.Equal(OrigemChaveAssinatura.BaseDados, _factory.Services.GetRequiredService<ChaveAssinaturaJwt>().Origem);
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var segredo = await db.SegredosSistema.SingleAsync(s => s.Nome == ChaveAssinatura.NomeSegredo);
        Assert.Equal(ChaveAssinatura.BytesGerados, Convert.FromBase64String(segredo.Valor).Length);
    }
}
