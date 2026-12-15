using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Seguranca;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CadeLabs.Tests;

/// <summary>P13b, bloco 2: regras puras dos refresh tokens e das chaves.</summary>
public class SessoesRegrasTests
{
    [Fact]
    public void Refresh_256BitsEHashSha256()
    {
        var t1 = TokensRefresh.Gerar();
        var t2 = TokensRefresh.Gerar();
        Assert.NotEqual(t1, t2);
        Assert.Equal(43, t1.Length); // 32 bytes em base64url sem '='
        Assert.DoesNotContain('+', t1 + t2);
        Assert.Equal(64, TokensRefresh.Hash(t1).Length);
        Assert.Equal(TokensRefresh.Hash(t1), TokensRefresh.Hash(t1));
        Assert.NotEqual(t1, TokensRefresh.Hash(t1));
    }

    [Fact]
    public void Chaves_KidEstavelEDuasAceites()
    {
        var a = ChaveAssinatura.Gerar();
        var b = ChaveAssinatura.Gerar();
        Assert.Equal(ChaveAssinatura.Kid(a), ChaveAssinatura.Kid(a));
        Assert.NotEqual(ChaveAssinatura.Kid(a), ChaveAssinatura.Kid(b));

        var chaves = new ChaveAssinaturaJwt();
        Assert.Empty(chaves.ParaValidar(null));
        chaves.Definir(b, OrigemChaveAssinatura.Efemera, anterior: a);
        Assert.Equal(ChaveAssinatura.Kid(b), chaves.Chave!.KeyId);
        Assert.Equal(2, chaves.ParaValidar(null).Count());
        Assert.Single(chaves.ParaValidar(ChaveAssinatura.Kid(a)));
        Assert.Empty(chaves.ParaValidar("k-desconhecido"));
    }
}

/// <summary>P13b, bloco 2: sessões pela API (Testing, BD em memória).</summary>
public class SessoesEndpointTests : IAsyncLifetime
{
    private const string PalavraPasse = ContasEndpointTests.PalavraPasse;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private readonly ApiFactory _factory = new();

    public async Task InitializeAsync() => await _factory.SemearAsync();
    public async Task DisposeAsync() => await _factory.DisposeAsync();

    private async Task<T> NaBaseAsync<T>(Func<AppDbContext, Task<T>> f)
    {
        using var s = _factory.Services.CreateScope();
        return await f(s.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    private Task<Utilizador> CriarContaAsync(PerfilUtilizador perfil, string email) => NaBaseAsync(async db =>
    {
        var u = new Utilizador
        {
            Email = email, NomeCompleto = $"{perfil} de teste", Perfil = perfil, Estado = EstadoUtilizador.Activo,
            PasswordHash = HashPalavraPasse.Gerar(PalavraPasse, 1000)
        };
        db.Utilizadores.Add(u);
        await db.SaveChangesAsync();
        return u;
    });

    private async Task<SessaoResponse> EntrarAsync(string email, string palavraPasse = PalavraPasse)
    {
        var r = await _factory.CreateClient().PostAsJsonAsync("/api/v1/auth/entrar", new { email, palavraPasse });
        r.EnsureSuccessStatusCode();
        return (await r.Content.ReadFromJsonAsync<SessaoResponse>(Json))!;
    }

    private async Task<HttpResponseMessage> RenovarAsync(string refresh) =>
        await _factory.CreateClient().PostAsJsonAsync("/api/v1/auth/renovar", new { refreshToken = refresh });

    private HttpClient Com(string accessToken)
    {
        var http = _factory.CreateClient();
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return http;
    }

    private async Task<HttpStatusCode> EuAsync(string accessToken) => (await Com(accessToken).GetAsync("/api/v1/auth/eu")).StatusCode;

    private static async Task<string?> CodigoAsync(HttpResponseMessage r) =>
        JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement.TryGetProperty("codigo", out var c) ? c.GetString() : null;

    private static JsonElement Payload(string jwt)
    {
        var parte = jwt.Split('.')[1].Replace('-', '+').Replace('_', '/');
        parte = parte.PadRight(parte.Length + (4 - parte.Length % 4) % 4, '=');
        return JsonDocument.Parse(Convert.FromBase64String(parte)).RootElement;
    }

    private static string Cabecalho(string jwt, string campo)
    {
        var parte = jwt.Split('.')[0].Replace('-', '+').Replace('_', '/');
        parte = parte.PadRight(parte.Length + (4 - parte.Length % 4) % 4, '=');
        return JsonDocument.Parse(Convert.FromBase64String(parte)).RootElement.GetProperty(campo).GetString()!;
    }

    [Fact]
    public async Task AccessToken_15MinutosComAsClaimsPedidas()
    {
        var u = await CriarContaAsync(PerfilUtilizador.Operador, "op@nossa.ao");
        var s = await EntrarAsync("op@nossa.ao");
        var p = Payload(s.AccessToken);
        Assert.Equal(u.Id.ToString(), p.GetProperty("sub").GetString());
        Assert.Equal("Operador", p.GetProperty("perfil").GetString());
        Assert.False(string.IsNullOrEmpty(p.GetProperty("jti").GetString()));
        Assert.Equal("cadelabs-api", p.GetProperty("iss").GetString());
        Assert.Equal("cadelabs", p.GetProperty("aud").GetString());
        Assert.Equal(15 * 60, p.GetProperty("exp").GetInt64() - p.GetProperty("iat").GetInt64());
        Assert.True(p.TryGetProperty("sid", out _));
        Assert.StartsWith("k", Cabecalho(s.AccessToken, "kid"));
        Assert.True((s.RefreshExpiraEm - DateTime.UtcNow).TotalDays is > 6.9 and <= 7);
    }

    [Fact]
    public async Task Refresh_GuardadoSoComoHash()
    {
        await CriarContaAsync(PerfilUtilizador.Operador, "op@nossa.ao");
        var s = await EntrarAsync("op@nossa.ao");
        var hashes = await NaBaseAsync(db => db.SessoesUtilizador.Select(x => x.HashRefresh).ToListAsync());
        Assert.DoesNotContain(s.RefreshToken, hashes);
        Assert.Contains(TokensRefresh.Hash(s.RefreshToken), hashes);
    }

    [Fact]
    public async Task Renovar_Roda_EReutilizacaoRevogaAFamilia()
    {
        await CriarContaAsync(PerfilUtilizador.Operador, "op@nossa.ao");
        var s1 = await EntrarAsync("op@nossa.ao");

        var r = await RenovarAsync(s1.RefreshToken);
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var s2 = (await r.Content.ReadFromJsonAsync<SessaoResponse>(Json))!;
        Assert.NotEqual(s1.RefreshToken, s2.RefreshToken);
        Assert.Equal(HttpStatusCode.OK, await EuAsync(s2.AccessToken));
        Assert.Equal(HttpStatusCode.OK, await EuAsync(s1.AccessToken)); // rodada: o access antigo vale até expirar

        // O refresh antigo volta a aparecer: alguém o copiou. Família inteira revogada.
        var reuso = await RenovarAsync(s1.RefreshToken);
        Assert.Equal(HttpStatusCode.Unauthorized, reuso.StatusCode);
        Assert.Equal("SESSAO_INVALIDA", await CodigoAsync(reuso));
        Assert.Equal(HttpStatusCode.Unauthorized, (await RenovarAsync(s2.RefreshToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, await EuAsync(s2.AccessToken));
        Assert.Equal(HttpStatusCode.Unauthorized, await EuAsync(s1.AccessToken));
        Assert.True(await NaBaseAsync(db => db.SessoesUtilizador.AnyAsync(x => x.MotivoRevogacao == MotivoRevogacaoSessao.Reutilizacao)));
        Assert.True(await NaBaseAsync(db => db.RegistosAuditoria.AnyAsync(x => x.Accao == "RefreshReutilizado")));
    }

    [Fact]
    public async Task Renovar_RefreshDesconhecido_401()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await RenovarAsync("nao-existe")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await RenovarAsync("")).StatusCode);
    }

    [Fact]
    public async Task Sair_RevogaASessao_EAsOutrasContinuam()
    {
        await CriarContaAsync(PerfilUtilizador.Operador, "op@nossa.ao");
        var telemovel = await EntrarAsync("op@nossa.ao");
        var portatil = await EntrarAsync("op@nossa.ao");

        Assert.Equal(HttpStatusCode.NoContent, (await Com(telemovel.AccessToken).PostAsync("/api/v1/auth/sair", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, await EuAsync(telemovel.AccessToken));
        Assert.Equal(HttpStatusCode.Unauthorized, (await RenovarAsync(telemovel.RefreshToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, await EuAsync(portatil.AccessToken));

        // Sair só com o refresh (access já expirado no front).
        Assert.Equal(HttpStatusCode.NoContent,
            (await _factory.CreateClient().PostAsJsonAsync("/api/v1/auth/sair", new { refreshToken = portatil.RefreshToken })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, await EuAsync(portatil.AccessToken));
    }

    [Fact]
    public async Task AlterarPalavraPasse_RevogaTodasAsSessoes()
    {
        await CriarContaAsync(PerfilUtilizador.Operador, "op@nossa.ao");
        var a = await EntrarAsync("op@nossa.ao");
        var b = await EntrarAsync("op@nossa.ao");
        (await Com(a.AccessToken).PostAsJsonAsync("/api/v1/auth/alterar-palavra-passe",
            new { palavraPasseActual = PalavraPasse, palavraPasseNova = "feijao-com-mandioca-9" })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized, await EuAsync(a.AccessToken));
        Assert.Equal(HttpStatusCode.Unauthorized, await EuAsync(b.AccessToken));
        Assert.Equal(HttpStatusCode.Unauthorized, (await RenovarAsync(b.RefreshToken)).StatusCode);
    }

    [Fact]
    public async Task Bloquear_RevogaTodasAsSessoes()
    {
        await CriarContaAsync(PerfilUtilizador.Gestor, "gestor@nossa.ao");
        var alvo = await CriarContaAsync(PerfilUtilizador.Operador, "op@nossa.ao");
        var gestor = await EntrarAsync("gestor@nossa.ao");
        var op = await EntrarAsync("op@nossa.ao");
        (await Com(gestor.AccessToken).PutAsJsonAsync($"/api/v1/utilizadores/{alvo.Id}/estado",
            new { estado = "Bloqueado", motivo = "Teste de bloqueio." })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized, await EuAsync(op.AccessToken));
        Assert.Equal(HttpStatusCode.Unauthorized, (await RenovarAsync(op.RefreshToken)).StatusCode);
    }

    [Fact]
    public async Task RotacaoDeChave_AnteriorValidaEAAntesDaAnteriorJaNao()
    {
        await CriarContaAsync(PerfilUtilizador.Gestor, "gestor@nossa.ao");
        var antes = await EntrarAsync("gestor@nossa.ao");
        var kidAntes = Cabecalho(antes.AccessToken, "kid");

        var r = await Com(antes.AccessToken).PostAsync("/api/v1/auth/chaves/rodar", null);
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var depois = await EntrarAsync("gestor@nossa.ao");
        Assert.NotEqual(kidAntes, Cabecalho(depois.AccessToken, "kid"));
        Assert.Equal(HttpStatusCode.OK, await EuAsync(antes.AccessToken));   // chave anterior ainda aceite
        Assert.Equal(HttpStatusCode.OK, await EuAsync(depois.AccessToken));

        (await Com(depois.AccessToken).PostAsync("/api/v1/auth/chaves/rodar", null)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized, await EuAsync(antes.AccessToken)); // já não é actual nem anterior
        Assert.Equal(HttpStatusCode.OK, await EuAsync(depois.AccessToken));
    }

    [Fact]
    public async Task RodarChave_SoGestor()
    {
        await CriarContaAsync(PerfilUtilizador.Operador, "op@nossa.ao");
        var op = await EntrarAsync("op@nossa.ao");
        Assert.Equal(HttpStatusCode.Forbidden, (await Com(op.AccessToken).PostAsync("/api/v1/auth/chaves/rodar", null)).StatusCode);
    }

    /// <summary>O percurso do front: registar um Cliente, entrar, renovar e sair; os tokens antigos deixam de valer.</summary>
    [Fact]
    public async Task Front_RegistarEntrarRenovarSair()
    {
        var http = _factory.CreateClient();
        (await http.PostAsJsonAsync("/api/v1/auth/registar", new
        {
            email = "rosa@exemplo.ao", nomeCompleto = "Rosa Cliente", palavraPasse = PalavraPasse, nif = "NIFROSA1", telefone = (string?)null
        })).EnsureSuccessStatusCode();
        var s1 = await EntrarAsync("rosa@exemplo.ao");
        Assert.Equal(PerfilUtilizador.Cliente, s1.Perfil);
        var s2 = (await (await RenovarAsync(s1.RefreshToken)).Content.ReadFromJsonAsync<SessaoResponse>(Json))!;
        Assert.Equal(HttpStatusCode.OK, await EuAsync(s2.AccessToken));
        Assert.Equal(HttpStatusCode.NoContent, (await Com(s2.AccessToken).PostAsJsonAsync("/api/v1/auth/sair", new { refreshToken = s2.RefreshToken })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, await EuAsync(s2.AccessToken));
        Assert.Equal(HttpStatusCode.Unauthorized, await EuAsync(s1.AccessToken));
        Assert.Equal(HttpStatusCode.Unauthorized, (await RenovarAsync(s2.RefreshToken)).StatusCode);
    }
}

/// <summary>Em produção as chaves ficam em segredos_sistema e a rotação grava a actual e a anterior.</summary>
public class RotacaoChaveProducaoTests : IAsyncLifetime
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
    public async Task Rodar_GravaActualEAnteriorNaBaseDeDados()
    {
        _ = _factory.CreateClient();
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var original = (await db.SegredosSistema.AsNoTracking().SingleAsync(s => s.Nome == ChaveAssinatura.NomeSegredo)).Valor;

        await scope.ServiceProvider.GetRequiredService<RotacaoChaveAssinatura>().RodarAsync(default);

        var segredos = await db.SegredosSistema.AsNoTracking().ToDictionaryAsync(s => s.Nome, s => s.Valor);
        Assert.Equal(original, segredos[ChaveAssinatura.NomeSegredoAnterior]);
        Assert.NotEqual(original, segredos[ChaveAssinatura.NomeSegredo]);
        var chaves = _factory.Services.GetRequiredService<ChaveAssinaturaJwt>();
        Assert.Equal(ChaveAssinatura.Kid(Convert.FromBase64String(original)), chaves.Anterior!.KeyId);
    }
}
