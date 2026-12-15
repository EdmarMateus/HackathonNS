using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Seguranca;
using CadeLabs.Application.Services;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CadeLabs.Tests;

/// <summary>P13b, blocos 5 e 6: regras puras (máscaras, origens do CORS, matriz).</summary>
public class SegurancaPendentesRegrasTests
{
    private sealed class Actor(PerfilActor perfil, Guid? agricultorId = null) : IActorContext
    {
        public PerfilActor Perfil => perfil;
        public string Nome => perfil.ToString();
        public Guid? AgricultorId => agricultorId;
    }

    [Theory]
    [InlineData("923100700", "******700")]
    [InlineData("AB123", "**123")]
    [InlineData("123", "***")]
    [InlineData("  12345 ", "**345")]
    public void Mascarar_DeixaSoOsUltimos3(string valor, string esperado) => Assert.Equal(esperado, MascaraDados.Mascarar(valor));

    [Fact]
    public void VeCompleto_SoOProprioClienteOOperadorEOSistema()
    {
        var dono = Guid.NewGuid();
        Assert.True(MascaraDados.VeCompleto(new Actor(PerfilActor.Agricultor, dono), dono));
        Assert.False(MascaraDados.VeCompleto(new Actor(PerfilActor.Agricultor, Guid.NewGuid()), dono));
        Assert.True(MascaraDados.VeCompleto(new Actor(PerfilActor.Operador), dono));
        Assert.True(MascaraDados.VeCompleto(new Actor(PerfilActor.Sistema), dono));
        Assert.False(MascaraDados.VeCompleto(new Actor(PerfilActor.Gestor), dono));
        Assert.False(MascaraDados.VeCompleto(new Actor(PerfilActor.Inspector), dono));
    }

    [Fact]
    public void OrigensCors_LocalhostSoEmDesenvolvimento()
    {
        string[] config = ["https://agro-yeto.vercel.app/", "http://localhost:5173", "http://127.0.0.1:3000", "http://exemplo.ao", "lixo"];
        Assert.Equal(["https://agro-yeto.vercel.app"], OrigensCors.Filtrar(config, desenvolvimento: false));
        Assert.Equal(["https://agro-yeto.vercel.app", "http://localhost:5173", "http://127.0.0.1:3000", "http://exemplo.ao"],
            OrigensCors.Filtrar(config, desenvolvimento: true));
    }

    [Fact]
    public void Matriz_UtilizadoresEAuditoriaDeSegurancaSoGestor()
    {
        Assert.Equal([PerfilUtilizador.Gestor], Politicas.Matriz[Politicas.PodeGerirUtilizadores]);
        Assert.Equal([PerfilUtilizador.Gestor], Politicas.Matriz[Politicas.PodeVerAuditoriaSeguranca]);
    }
}

/// <summary>P13b, bloco 5: cabeçalhos, cache e máscaras pela API.</summary>
public class CabecalhosSegurancaTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private readonly ApiFactory _factory = new();

    public async Task InitializeAsync() => await _factory.SemearAsync();
    public async Task DisposeAsync() => await _factory.DisposeAsync();

    private HttpClient Como(string perfil, Guid? agricultorId = null)
    {
        var http = _factory.CreateClient();
        http.DefaultRequestHeaders.Add("X-Demo-Perfil", perfil);
        if (agricultorId is { } a) http.DefaultRequestHeaders.Add("X-Demo-AgricultorId", a.ToString());
        return http;
    }

    [Theory]
    [InlineData("/health")]
    [InlineData("/api/v1/auth/eu")]          // 401
    [InlineData("/api/v1/nao-existe")]       // 401 pela política de reserva
    public async Task CabecalhosEmTodasAsRespostas(string caminho)
    {
        var r = await _factory.CreateClient().GetAsync(caminho);
        Assert.Equal("nosniff", r.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("no-referrer", r.Headers.GetValues("Referrer-Policy").Single());
        Assert.Equal("DENY", r.Headers.GetValues("X-Frame-Options").Single());
        Assert.Contains("frame-ancestors 'none'", r.Headers.GetValues("Content-Security-Policy").Single());
    }

    [Fact]
    public async Task Auth_SempreNoStore_EPublicoSemAutenticacaoNao()
    {
        var entrar = await _factory.CreateClient().PostAsJsonAsync("/api/v1/auth/entrar", new { email = "x@nossa.ao", palavraPasse = "errada-errada-1" });
        Assert.Equal(HttpStatusCode.Unauthorized, entrar.StatusCode);
        Assert.True(entrar.Headers.CacheControl!.NoStore);

        var saude = await _factory.CreateClient().GetAsync("/health");
        Assert.Null(saude.Headers.CacheControl);
    }

    [Fact]
    public async Task PedidoAutenticado_NoStore()
    {
        var r = await Como("Gestor").GetAsync("/api/v1/agricultores");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.True(r.Headers.CacheControl!.NoStore);
    }

    [Fact]
    public async Task TelefoneENif_MascaradosMenosParaOProprioEOOperador()
    {
        var criado = await Como("Gestor").PostAsJsonAsync("/api/v1/agricultores",
            new { nome = "Maria Teste", email = "maria@exemplo.ao", nif = "005123456LA041", telefone = "923100700" });
        Assert.Equal(HttpStatusCode.Created, criado.StatusCode);
        var paraGestor = (await criado.Content.ReadFromJsonAsync<AgricultorResponse>(Json))!;
        Assert.Equal("***********041", paraGestor.Nif);
        Assert.Equal("******700", paraGestor.Telefone);
        Assert.Equal("maria@exemplo.ao", paraGestor.Email);

        var paraOperador = (await Como("Operador").GetFromJsonAsync<AgricultorResponse>($"/api/v1/agricultores/{paraGestor.Id}", Json))!;
        Assert.Equal("005123456LA041", paraOperador.Nif);
        Assert.Equal("923100700", paraOperador.Telefone);

        var lista = (await Como("Gestor").GetFromJsonAsync<List<AgricultorResponse>>("/api/v1/agricultores", Json))!;
        Assert.All(lista, a => Assert.StartsWith("*", a.Nif));
    }
}

/// <summary>P13b, bloco 6: auditoria de segurança com IP, user-agent e CorrelationId.</summary>
public class AuditoriaSegurancaTests : IAsyncLifetime
{
    private const string PalavraPasse = ContasEndpointTests.PalavraPasse;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private readonly ApiFactoryAbuso _factory = new();

    public async Task InitializeAsync()
    {
        // O JwtBearer valida a validade do access token pela hora do sistema: o relógio da API tem de coincidir.
        _factory.Relogio.AgoraUtc = DateTime.UtcNow;
        await _factory.SemearAsync();
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    private async Task<Utilizador> CriarContaAsync(string email, PerfilUtilizador perfil = PerfilUtilizador.Operador)
    {
        using var s = _factory.Services.CreateScope();
        var db = s.ServiceProvider.GetRequiredService<AppDbContext>();
        var u = new Utilizador
        {
            Email = email, NomeCompleto = $"{perfil} de teste", Perfil = perfil, Estado = EstadoUtilizador.Activo,
            PasswordHash = HashPalavraPasse.Gerar(PalavraPasse, 1000)
        };
        db.Utilizadores.Add(u);
        await db.SaveChangesAsync();
        return u;
    }

    private async Task<HttpResponseMessage> EntrarAsync(string email, string palavraPasse, string correlacao = "teste-1")
    {
        var pedido = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/entrar") { Content = JsonContent.Create(new { email, palavraPasse }) };
        pedido.Headers.Add("X-Forwarded-For", "203.0.113.7");
        pedido.Headers.Add("X-Correlation-Id", correlacao);
        pedido.Headers.UserAgent.ParseAdd("TesteSeguranca/1.0");
        return await _factory.CreateClient().SendAsync(pedido);
    }

    private async Task<List<EventoSeguranca>> EventosAsync()
    {
        using var s = _factory.Services.CreateScope();
        return await s.ServiceProvider.GetRequiredService<AppDbContext>().EventosSeguranca.AsNoTracking().OrderBy(e => e.Em).ToListAsync();
    }

    private HttpClient Com(string token)
    {
        var http = _factory.CreateClient();
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return http;
    }

    [Fact]
    public async Task EntradaOkEFalhada_ComIpUserAgentECorrelacao_ESemPalavraPasse()
    {
        var u = await CriarContaAsync("op@nossa.ao");
        Assert.Equal(HttpStatusCode.Unauthorized, (await EntrarAsync("op@nossa.ao", "errada-errada-1", "c-falha")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await EntrarAsync("op@nossa.ao", PalavraPasse, "c-ok")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await EntrarAsync("ninguem@nossa.ao", "errada-errada-1")).StatusCode);

        var eventos = await EventosAsync();
        var falha = eventos.Single(e => e.Tipo == TipoEventoSeguranca.EntradaFalhada && e.UtilizadorId == u.Id);
        Assert.Equal("203.0.113.7", falha.Ip);
        Assert.Equal("TesteSeguranca/1.0", falha.UserAgent);
        Assert.Equal("c-falha", falha.CorrelationId);
        Assert.Equal("o***@nossa.ao", falha.EmailMascarado);
        Assert.Equal(AuditoriaSegurancaService.Anonimo, falha.Actor);
        Assert.Equal("c-ok", eventos.Single(e => e.Tipo == TipoEventoSeguranca.EntradaComSucesso).CorrelationId);
        var semConta = eventos.Single(e => e.Tipo == TipoEventoSeguranca.EntradaFalhada && e.UtilizadorId is null);
        Assert.Equal("n***@nossa.ao", semConta.EmailMascarado);
        Assert.DoesNotContain(eventos, e => e.Detalhe.Contains("errada") || e.Detalhe.Contains(PalavraPasse));
        Assert.DoesNotContain(eventos, e => (e.EmailMascarado ?? "").Contains("op@") || (e.EmailMascarado ?? "").Contains("ninguem"));
    }

    [Fact]
    public async Task Bloqueio_RegistaFalhasBloqueioERecusa()
    {
        var u = await CriarContaAsync("op@nossa.ao");
        for (var i = 0; i < 5; i++) await EntrarAsync("op@nossa.ao", "errada-errada-1");
        Assert.Equal(HttpStatusCode.TooManyRequests, (await EntrarAsync("op@nossa.ao", PalavraPasse)).StatusCode);

        var eventos = (await EventosAsync()).Where(e => e.UtilizadorId == u.Id).ToList();
        Assert.Equal(6, eventos.Count(e => e.Tipo == TipoEventoSeguranca.EntradaFalhada)); // 5 erradas + 1 recusada
        Assert.Single(eventos, e => e.Tipo == TipoEventoSeguranca.BloqueioTemporario);
        Assert.DoesNotContain(eventos, e => e.Tipo == TipoEventoSeguranca.EntradaComSucesso);
    }

    [Fact]
    public async Task ContaEstadoPalavraPasseRefreshESaida_Registados()
    {
        var gestor = await CriarContaAsync("gestor@nossa.ao", PerfilUtilizador.Gestor);
        var tokenGestor = (await (await EntrarAsync("gestor@nossa.ao", PalavraPasse)).Content.ReadFromJsonAsync<SessaoResponse>(Json))!.AccessToken;
        var criado = await Com(tokenGestor).PostAsJsonAsync("/api/v1/utilizadores",
            new { email = "insp@nossa.ao", nomeCompleto = "Inspector Novo", palavraPasse = PalavraPasse, perfil = "Inspector" });
        Assert.Equal(HttpStatusCode.Created, criado.StatusCode);
        var novo = (await criado.Content.ReadFromJsonAsync<UtilizadorResponse>(Json))!;
        Assert.Equal(HttpStatusCode.OK, (await Com(tokenGestor).PutAsJsonAsync($"/api/v1/utilizadores/{novo.Id}/estado",
            new { estado = "Bloqueado", motivo = "Teste de auditoria" })).StatusCode);

        var op = await CriarContaAsync("op@nossa.ao");
        var s1 = (await (await EntrarAsync("op@nossa.ao", PalavraPasse)).Content.ReadFromJsonAsync<SessaoResponse>(Json))!;
        var renovar = await _factory.CreateClient().PostAsJsonAsync("/api/v1/auth/renovar", new { refreshToken = s1.RefreshToken });
        var s2 = (await renovar.Content.ReadFromJsonAsync<SessaoResponse>(Json))!;
        await _factory.CreateClient().PostAsJsonAsync("/api/v1/auth/renovar", new { refreshToken = s1.RefreshToken }); // reutilizado

        var op2 = await CriarContaAsync("op2@nossa.ao");
        var s3 = (await (await EntrarAsync("op2@nossa.ao", PalavraPasse)).Content.ReadFromJsonAsync<SessaoResponse>(Json))!;
        Assert.Equal(HttpStatusCode.NoContent, (await Com(s3.AccessToken).PostAsJsonAsync("/api/v1/auth/alterar-palavra-passe",
            new { palavraPasseActual = PalavraPasse, palavraPasseNova = "OutraFrase-Longa-77" })).StatusCode);
        var s4 = (await (await EntrarAsync("op2@nossa.ao", "OutraFrase-Longa-77")).Content.ReadFromJsonAsync<SessaoResponse>(Json))!;
        Assert.Equal(HttpStatusCode.NoContent, (await Com(s4.AccessToken).PostAsync("/api/v1/auth/sair", null)).StatusCode);

        var eventos = await EventosAsync();
        var criacao = eventos.Single(e => e.Tipo == TipoEventoSeguranca.ContaCriada && e.UtilizadorId == novo.Id);
        Assert.Equal("Gestor de teste", criacao.Actor);
        Assert.Contains(eventos, e => e.Tipo == TipoEventoSeguranca.EstadoContaAlterado && e.UtilizadorId == novo.Id && e.Detalhe.Contains("Teste de auditoria"));
        Assert.Contains(eventos, e => e.Tipo == TipoEventoSeguranca.RefreshReutilizado && e.UtilizadorId == op.Id);
        Assert.Contains(eventos, e => e.Tipo == TipoEventoSeguranca.PalavraPasseAlterada && e.UtilizadorId == op2.Id);
        Assert.Contains(eventos, e => e.Tipo == TipoEventoSeguranca.Saida && e.UtilizadorId == op2.Id);
        Assert.NotEqual(s1.RefreshToken, s2.RefreshToken);
        Assert.DoesNotContain(eventos, e => e.Detalhe.Contains(s1.RefreshToken) || e.Detalhe.Contains(PalavraPasse));
        _ = gestor;
    }

    [Fact]
    public async Task Endpoint_SoGestor_EFiltraPorTipoEUtilizador()
    {
        var u = await CriarContaAsync("op@nossa.ao");
        await EntrarAsync("op@nossa.ao", "errada-errada-1");
        await EntrarAsync("op@nossa.ao", PalavraPasse);
        await EntrarAsync("outro@nossa.ao", "errada-errada-1");

        var operador = _factory.CreateClient();
        operador.DefaultRequestHeaders.Add("X-Demo-Perfil", "Operador");
        Assert.Equal(HttpStatusCode.Forbidden, (await operador.GetAsync("/api/v1/auditoria/seguranca")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync("/api/v1/auditoria/seguranca")).StatusCode);

        var gestor = _factory.CreateClient();
        gestor.DefaultRequestHeaders.Add("X-Demo-Perfil", "Gestor");
        var todos = (await gestor.GetFromJsonAsync<List<EventoSegurancaResponse>>("/api/v1/auditoria/seguranca", Json))!;
        Assert.Equal(3, todos.Count);
        var falhas = (await gestor.GetFromJsonAsync<List<EventoSegurancaResponse>>("/api/v1/auditoria/seguranca?tipo=EntradaFalhada", Json))!;
        Assert.Equal(2, falhas.Count);
        var doOp = (await gestor.GetFromJsonAsync<List<EventoSegurancaResponse>>("/api/v1/auditoria/seguranca?utilizador=OP@nossa.ao", Json))!;
        Assert.Equal(2, doOp.Count);
        Assert.All(doOp, e => Assert.Equal(u.Id, e.UtilizadorId));
        Assert.Equal(2, (await gestor.GetFromJsonAsync<List<EventoSegurancaResponse>>($"/api/v1/auditoria/seguranca?utilizador={u.Id}", Json))!.Count);
        Assert.Empty((await gestor.GetFromJsonAsync<List<EventoSegurancaResponse>>("/api/v1/auditoria/seguranca?utilizador=outro@nossa.ao", Json))!);
        Assert.Equal(HttpStatusCode.BadRequest, (await gestor.GetAsync("/api/v1/auditoria/seguranca?tipo=Inventado")).StatusCode);
    }
}

/// <summary>Janela de tolerância para renovações simultâneas com o mesmo refresh.</summary>
public class ToleranciaRenovacaoTests : IAsyncLifetime
{
    private sealed class Factory : ApiFactoryAbuso
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.UseSetting("Autenticacao:SegundosToleranciaRenovacao", "30");
        }
    }

    private const string PalavraPasse = ContasEndpointTests.PalavraPasse;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private readonly Factory _factory = new();

    public async Task InitializeAsync() => await _factory.SemearAsync();
    public async Task DisposeAsync() => await _factory.DisposeAsync();

    private Task<HttpResponseMessage> RenovarAsync(string refresh) =>
        _factory.CreateClient().PostAsJsonAsync("/api/v1/auth/renovar", new { refreshToken = refresh });

    private static async Task<string?> CodigoAsync(HttpResponseMessage r) =>
        JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement.TryGetProperty("codigo", out var c) ? c.GetString() : null;

    [Fact]
    public async Task DentroDaTolerancia_NaoRevoga_DepoisRevoga()
    {
        using (var s = _factory.Services.CreateScope())
        {
            var db = s.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Utilizadores.Add(new Utilizador
            {
                Email = "op@nossa.ao", NomeCompleto = "Operador", Perfil = PerfilUtilizador.Operador, Estado = EstadoUtilizador.Activo,
                PasswordHash = HashPalavraPasse.Gerar(PalavraPasse, 1000)
            });
            await db.SaveChangesAsync();
        }
        var entrar = await _factory.CreateClient().PostAsJsonAsync("/api/v1/auth/entrar", new { email = "op@nossa.ao", palavraPasse = PalavraPasse });
        var s1 = (await entrar.Content.ReadFromJsonAsync<SessaoResponse>(Json))!;
        var s2 = (await (await RenovarAsync(s1.RefreshToken)).Content.ReadFromJsonAsync<SessaoResponse>(Json))!;

        _factory.Relogio.AgoraUtc = _factory.Relogio.AgoraUtc.AddSeconds(10);
        var concorrente = await RenovarAsync(s1.RefreshToken);
        Assert.Equal(HttpStatusCode.Unauthorized, concorrente.StatusCode);
        Assert.Equal("RENOVACAO_CONCORRENTE", await CodigoAsync(concorrente));
        var s3 = await RenovarAsync(s2.RefreshToken); // a família continua válida
        Assert.Equal(HttpStatusCode.OK, s3.StatusCode);
        var s3r = (await s3.Content.ReadFromJsonAsync<SessaoResponse>(Json))!;

        // Passada a tolerância, o refresh antigo volta a ser tratado como roubo.
        _factory.Relogio.AgoraUtc = _factory.Relogio.AgoraUtc.AddSeconds(60);
        var reuso = await RenovarAsync(s2.RefreshToken);
        Assert.Equal("SESSAO_INVALIDA", await CodigoAsync(reuso));
        Assert.Equal(HttpStatusCode.Unauthorized, (await RenovarAsync(s3r.RefreshToken)).StatusCode);
    }
}

/// <summary>A mensagem do 429 depende da política (público ≠ uploads).</summary>
public class MensagemLimitePublicoTests : IAsyncLifetime
{
    private sealed class Factory : ApiFactory
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.UseSetting("Autenticacao:PedidosPublicosPorMinuto", "1");
        }
    }

    private readonly Factory _factory = new();
    public Task InitializeAsync() => Task.CompletedTask;
    public async Task DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task LimitePublico_NaoFalaEmUploads()
    {
        var http = _factory.CreateClient();
        await http.PostAsJsonAsync("/api/v1/auth/entrar", new { email = "a@nossa.ao", palavraPasse = "errada-errada-1" });
        var r = await http.PostAsJsonAsync("/api/v1/auth/entrar", new { email = "a@nossa.ao", palavraPasse = "errada-errada-1" });
        Assert.Equal(HttpStatusCode.TooManyRequests, r.StatusCode);
        var detalhe = JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement.GetProperty("detail").GetString()!;
        Assert.DoesNotContain("upload", detalhe);
        Assert.Contains("1 pedidos por minuto", detalhe);
    }
}

/// <summary>Chave na BD: outra instância roda-a e esta relê-a sem reiniciar.</summary>
public class RecargaChavesTests : IAsyncLifetime
{
    private sealed class Factory : ApiFactory
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.UseEnvironment("Production");
            builder.UseSetting("Autenticacao:SegundosRecargaChaves", "0"); // o teste chama a leitura à mão
        }
    }

    private readonly Factory _factory = new();
    public Task InitializeAsync() => Task.CompletedTask;
    public async Task DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task RotacaoNoutraInstancia_ChegaNaRecarga()
    {
        _ = _factory.CreateClient();
        var chave = _factory.Services.GetRequiredService<ChaveAssinaturaJwt>();
        Assert.Equal(OrigemChaveAssinatura.BaseDados, chave.Origem);
        var antiga = chave.Chave!.Key;

        // "Outra instância" roda a chave directamente na BD.
        var nova = ChaveAssinatura.Gerar();
        using (var s = _factory.Services.CreateScope())
        {
            var db = s.ServiceProvider.GetRequiredService<AppDbContext>();
            (await db.SegredosSistema.SingleAsync(x => x.Nome == ChaveAssinatura.NomeSegredo)).Valor = Convert.ToBase64String(nova);
            db.SegredosSistema.Add(new SegredoSistema { Nome = ChaveAssinatura.NomeSegredoAnterior, Valor = Convert.ToBase64String(antiga) });
            await db.SaveChangesAsync();
        }

        Assert.True(await RecargaChavesAssinatura.LerAsync(_factory.Services.GetRequiredService<IServiceScopeFactory>(), chave, default));
        Assert.Equal(ChaveAssinatura.Kid(nova), chave.Chave!.KeyId);
        Assert.Equal(ChaveAssinatura.Kid(antiga), chave.Anterior!.KeyId);
    }
}
