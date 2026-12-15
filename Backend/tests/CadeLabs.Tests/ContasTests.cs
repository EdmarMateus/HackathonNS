using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CadeLabs.Api.Seguranca;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Seguranca;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CadeLabs.Tests;

/// <summary>P13b, bloco 1: regras puras do hash e da política de palavra-passe.</summary>
public class ContasRegrasTests
{
    private static readonly OpcoesContas Opcoes = new();

    [Fact]
    public void Hash_FormatoVerificacaoESalPorUtilizador()
    {
        var h1 = HashPalavraPasse.Gerar("uma frase bem comprida", 1000);
        var h2 = HashPalavraPasse.Gerar("uma frase bem comprida", 1000);
        var partes = h1.Split('$');
        Assert.Equal(["pbkdf2", "1000"], partes[..2]);
        Assert.Equal(HashPalavraPasse.BytesSal, Convert.FromBase64String(partes[2]).Length);
        Assert.Equal(HashPalavraPasse.BytesHash, Convert.FromBase64String(partes[3]).Length);
        Assert.NotEqual(h1, h2); // sal aleatório
        Assert.True(HashPalavraPasse.Verificar("uma frase bem comprida", h1));
        Assert.False(HashPalavraPasse.Verificar("uma frase bem comprid", h1));
    }

    [Theory]
    [InlineData("")]
    [InlineData("texto")]
    [InlineData("pbkdf2$abc$x$y")]
    [InlineData("pbkdf2$1000$c2Fs$aGFzaA==")] // tamanhos errados
    public void Hash_FormatoInvalido_NaoVerificaENaoLanca(string guardado)
    {
        Assert.False(HashPalavraPasse.Verificar("qualquer", guardado));
        Assert.True(HashPalavraPasse.PrecisaActualizar(guardado, 1000));
    }

    [Fact]
    public void Hash_SobeAsIteracoes()
    {
        var antigo = HashPalavraPasse.Gerar("uma frase bem comprida", 500);
        Assert.True(HashPalavraPasse.PrecisaActualizar(antigo, 1000));
        Assert.False(HashPalavraPasse.PrecisaActualizar(antigo, 500));
        Assert.True(HashPalavraPasse.Verificar("uma frase bem comprida", antigo)); // continua a valer
    }

    [Theory]
    [InlineData("curta1!", "ana@x.ao")]              // < 10 nas contas internas
    [InlineData("ana@x.ao", "ana@x.ao")]             // igual ao email
    [InlineData("ANA@X.AO", "ana@x.ao")]
    [InlineData("Password123!", "ana@x.ao")]         // palavra proibida com dígitos e símbolos
    [InlineData("1234angola!!", "ana@x.ao")]
    public void Politica_Recusa_ContasInternas(string palavraPasse, string email)
    {
        foreach (var perfil in new[] { PerfilUtilizador.Gestor, PerfilUtilizador.Operador, PerfilUtilizador.Inspector })
            Assert.NotEmpty(PoliticaPalavraPasse.Validar(palavraPasse, email, perfil, Opcoes));
    }

    [Theory]
    [InlineData("mandioca-no-quintal-7", "ana@x.ao")]
    [InlineData("passwordnaoeisto", "ana@x.ao")]
    public void Politica_Aceita_TodosOsPerfis(string palavraPasse, string email)
    {
        foreach (var perfil in Enum.GetValues<PerfilUtilizador>())
            Assert.Empty(PoliticaPalavraPasse.Validar(palavraPasse, email, perfil, Opcoes));
    }

    [Theory]
    [InlineData(PerfilUtilizador.Cliente, "milho7", true)]        // 6: mínimo do Cliente
    [InlineData(PerfilUtilizador.Cliente, "milh7", false)]        // 5
    [InlineData(PerfilUtilizador.Gestor, "milho7", false)]
    [InlineData(PerfilUtilizador.Operador, "milho-7-ab", true)]   // 10: mínimo das contas internas
    [InlineData(PerfilUtilizador.Operador, "milho-7-a", false)]   // 9
    [InlineData(PerfilUtilizador.Inspector, "milho-7-a", false)]
    [InlineData(PerfilUtilizador.Gestor, "milho-7-ab", true)]
    public void Politica_MinimoPorPerfil(PerfilUtilizador perfil, string palavraPasse, bool aceite)
    {
        var erros = PoliticaPalavraPasse.Validar(palavraPasse, "ana@x.ao", perfil, Opcoes);
        Assert.Equal(aceite, erros.Count == 0);
        if (!aceite)
            Assert.Contains($"pelo menos {PoliticaPalavraPasse.Minimo(perfil, Opcoes)} caracteres", Assert.Single(erros));
    }

    [Fact]
    public void Politica_Cliente_MantemEmailEPalavrasComuns()
    {
        Assert.Contains("igual ao email", Assert.Single(PoliticaPalavraPasse.Validar("ana@x.ao", "ana@x.ao", PerfilUtilizador.Cliente, Opcoes)));
        Assert.Contains("igual ao email", Assert.Single(PoliticaPalavraPasse.Validar("anabela", "anabela@x.ao", PerfilUtilizador.Cliente, Opcoes)));
        Assert.Contains("muito comum", Assert.Single(PoliticaPalavraPasse.Validar("senha1", "ana@x.ao", PerfilUtilizador.Cliente, Opcoes)));
    }

    [Fact]
    public void Politica_MinimosConfiguraveis()
    {
        var opcoes = new OpcoesContas { MinimoCaracteresCliente = 8, MinimoCaracteresInterno = 12 };
        Assert.NotEmpty(PoliticaPalavraPasse.Validar("milho-7", "ana@x.ao", PerfilUtilizador.Cliente, opcoes));
        Assert.Empty(PoliticaPalavraPasse.Validar("milho-77", "ana@x.ao", PerfilUtilizador.Cliente, opcoes));
        Assert.NotEmpty(PoliticaPalavraPasse.Validar("milho-7-abc", "ana@x.ao", PerfilUtilizador.Operador, opcoes));
        Assert.Empty(PoliticaPalavraPasse.Validar("milho-7-abcd", "ana@x.ao", PerfilUtilizador.Operador, opcoes));
    }

    [Fact]
    public void Email_NormalizadoEMascarado()
    {
        Assert.Equal("ana@x.ao", PoliticaPalavraPasse.NormalizarEmail("  Ana@X.AO "));
        Assert.Equal("a***@x.ao", PoliticaPalavraPasse.MascararEmail("ana@x.ao"));
        Assert.Equal("***", PoliticaPalavraPasse.MascararEmail("sem-arroba"));
    }
}

/// <summary>P13b, bloco 1: registo, entrada, eu, palavra-passe e contas internas pela API.</summary>
public class ContasEndpointTests : IAsyncLifetime
{
    public const string PalavraPasse = "mandioca-no-quintal-7";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private readonly ApiFactory _factory = new();

    public async Task InitializeAsync() => await _factory.SemearAsync();
    public async Task DisposeAsync() => await _factory.DisposeAsync();

    private async Task<T> NaBaseAsync<T>(Func<AppDbContext, Task<T>> f)
    {
        using var s = _factory.Services.CreateScope();
        return await f(s.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    private Task<Utilizador> CriarContaAsync(PerfilUtilizador perfil, string email, int iteracoes = 1000) => NaBaseAsync(async db =>
    {
        var u = new Utilizador
        {
            Email = email, NomeCompleto = $"{perfil} de teste", Perfil = perfil, Estado = EstadoUtilizador.Activo,
            PasswordHash = HashPalavraPasse.Gerar(PalavraPasse, iteracoes)
        };
        db.Utilizadores.Add(u);
        await db.SaveChangesAsync();
        return u;
    });

    private async Task<HttpResponseMessage> EntrarAsync(string email, string palavraPasse) =>
        await _factory.CreateClient().PostAsJsonAsync("/api/v1/auth/entrar", new { email, palavraPasse });

    private async Task<HttpClient> SessaoAsync(string email, string palavraPasse = PalavraPasse)
    {
        var r = await EntrarAsync(email, palavraPasse);
        r.EnsureSuccessStatusCode();
        var s = (await r.Content.ReadFromJsonAsync<SessaoResponse>(Json))!;
        var http = _factory.CreateClient();
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", s.AccessToken);
        return http;
    }

    private static async Task<string?> CodigoAsync(HttpResponseMessage r) =>
        JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement.TryGetProperty("codigo", out var c) ? c.GetString() : null;

    private static object Registo(string email, string nif = "123456789LA042", string? palavraPasse = null) =>
        new { email, nomeCompleto = "Maria Cliente", palavraPasse = palavraPasse ?? PalavraPasse, nif, telefone = "923000111" };

    [Fact]
    public async Task Registar_Entrar_Eu_DoCliente()
    {
        var r = await _factory.CreateClient().PostAsJsonAsync("/api/v1/auth/registar", Registo(" Maria@Exemplo.AO "));
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        var conta = (await r.Content.ReadFromJsonAsync<UtilizadorResponse>(Json))!;
        Assert.Equal("maria@exemplo.ao", conta.Email);
        Assert.Equal(PerfilUtilizador.Cliente, conta.Perfil);
        Assert.NotNull(conta.AgricultorId);
        Assert.True(await NaBaseAsync(db => db.Agricultores.AnyAsync(a => a.Id == conta.AgricultorId && a.Email == "maria@exemplo.ao")));
        Assert.DoesNotContain(PalavraPasse, await r.Content.ReadAsStringAsync());

        var http = await SessaoAsync("maria@exemplo.ao");
        var eu = (await http.GetFromJsonAsync<EuResponse>("/api/v1/auth/eu", Json))!;
        Assert.Equal(conta.Id, eu.Id);
        Assert.Equal(PerfilUtilizador.Cliente, eu.Perfil);
        Assert.Equal(conta.AgricultorId, eu.AgricultorId);
        Assert.Contains(Politicas.PodeVerDadosProprios, eu.Permissoes);
        Assert.DoesNotContain(Politicas.PodeVerCarteira, eu.Permissoes);
        Assert.NotNull(await NaBaseAsync(db => db.Utilizadores.Where(u => u.Id == conta.Id).Select(u => u.UltimoLoginEm).SingleAsync()));
    }

    [Fact]
    public async Task Registar_LigaAgricultorExistente_SoComEmailENifIguais()
    {
        var agricultor = await NaBaseAsync(async db =>
        {
            var a = new Agricultor { Nome = "João", Email = "joao@exemplo.ao", Nif = "NIFJOAO1" };
            db.Agricultores.Add(a);
            await db.SaveChangesAsync();
            return a;
        });
        var http = _factory.CreateClient();
        var errado = await http.PostAsJsonAsync("/api/v1/auth/registar", Registo("joao@exemplo.ao", "OUTRONIF"));
        Assert.Equal(HttpStatusCode.BadRequest, errado.StatusCode);
        Assert.Equal(ContaServiceCodigos.RegistoIndisponivel, await CodigoAsync(errado));

        var certo = await http.PostAsJsonAsync("/api/v1/auth/registar", Registo("joao@exemplo.ao", "nifjoao1"));
        Assert.Equal(HttpStatusCode.Created, certo.StatusCode);
        Assert.Equal(agricultor.Id, (await certo.Content.ReadFromJsonAsync<UtilizadorResponse>(Json))!.AgricultorId);

        // Segunda conta para o mesmo email: a mesma resposta genérica.
        var repetido = await http.PostAsJsonAsync("/api/v1/auth/registar", Registo("joao@exemplo.ao", "NIFJOAO1"));
        Assert.Equal(ContaServiceCodigos.RegistoIndisponivel, await CodigoAsync(repetido));
        // NIF de outro agricultor com email novo: idem.
        var nifAlheio = await http.PostAsJsonAsync("/api/v1/auth/registar", Registo("outro@exemplo.ao", "NIFJOAO1"));
        Assert.Equal(ContaServiceCodigos.RegistoIndisponivel, await CodigoAsync(nifAlheio));
    }

    [Fact]
    public async Task Registar_PalavraPasseFraca_400ComErroPorCampo()
    {
        var r = await _factory.CreateClient().PostAsJsonAsync("/api/v1/auth/registar", Registo("fraca@exemplo.ao", palavraPasse: "Password123!"));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains("palavraPasse", await r.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Registar_Cliente_Aceita6Caracteres_Recusa5()
    {
        var http = _factory.CreateClient();
        var curta = await http.PostAsJsonAsync("/api/v1/auth/registar", Registo("curta@exemplo.ao", "NIFCURTA1", "milh7"));
        Assert.Equal(HttpStatusCode.BadRequest, curta.StatusCode);
        Assert.Contains("pelo menos 6 caracteres", await curta.Content.ReadAsStringAsync());
        var seis = await http.PostAsJsonAsync("/api/v1/auth/registar", Registo("seis@exemplo.ao", "NIFSEIS1", "milho7"));
        Assert.Equal(HttpStatusCode.Created, seis.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await EntrarAsync("seis@exemplo.ao", "milho7")).StatusCode);
    }

    [Fact]
    public async Task CriarContaInterna_Exige10Caracteres()
    {
        await CriarContaAsync(PerfilUtilizador.Gestor, "gestor@nossa.ao");
        var gestor = await SessaoAsync("gestor@nossa.ao");
        var seis = await gestor.PostAsJsonAsync("/api/v1/utilizadores",
            new { email = "op6@nossa.ao", nomeCompleto = "Operador Seis", palavraPasse = "milho7", perfil = "Operador" });
        Assert.Equal(HttpStatusCode.BadRequest, seis.StatusCode);
        Assert.Contains("pelo menos 10 caracteres", await seis.Content.ReadAsStringAsync());
        var dez = await gestor.PostAsJsonAsync("/api/v1/utilizadores",
            new { email = "op10@nossa.ao", nomeCompleto = "Operador Dez", palavraPasse = "milho-7-ab", perfil = "Operador" });
        Assert.Equal(HttpStatusCode.Created, dez.StatusCode);
    }

    [Fact]
    public async Task Entrar_ErroIgualParaEmailInexistenteEPalavraPasseErrada()
    {
        await CriarContaAsync(PerfilUtilizador.Operador, "op@nossa.ao");
        var inexistente = await EntrarAsync("ninguem@nossa.ao", PalavraPasse);
        var errada = await EntrarAsync("op@nossa.ao", "outra-palavra-passe");
        Assert.Equal(HttpStatusCode.Unauthorized, inexistente.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, errada.StatusCode);
        Assert.Equal(await inexistente.Content.ReadAsStringAsync(), await errada.Content.ReadAsStringAsync());
        Assert.Equal(ContaServiceCodigos.CredenciaisInvalidas, await CodigoAsync(errada));
    }

    [Fact]
    public async Task Entrar_SobeAsIteracoesDoHashAntigo()
    {
        var u = await CriarContaAsync(PerfilUtilizador.Operador, "antigo@nossa.ao", iteracoes: 500);
        (await EntrarAsync("antigo@nossa.ao", PalavraPasse)).EnsureSuccessStatusCode();
        var hash = await NaBaseAsync(db => db.Utilizadores.Where(x => x.Id == u.Id).Select(x => x.PasswordHash).SingleAsync());
        Assert.StartsWith("pbkdf2$1000$", hash);
    }

    [Fact]
    public async Task Gestor_CriaContasInternas_EOutrosNao()
    {
        await CriarContaAsync(PerfilUtilizador.Gestor, "gestor@nossa.ao");
        await CriarContaAsync(PerfilUtilizador.Operador, "op@nossa.ao");
        var gestor = await SessaoAsync("gestor@nossa.ao");
        var operador = await SessaoAsync("op@nossa.ao");
        var novo = new { email = "inspector@nossa.ao", nomeCompleto = "Ines Inspectora", perfil = "Inspector", palavraPasse = PalavraPasse };

        Assert.Equal(HttpStatusCode.Forbidden, (await operador.PostAsJsonAsync("/api/v1/utilizadores", novo)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().PostAsJsonAsync("/api/v1/utilizadores", novo)).StatusCode);
        var r = await gestor.PostAsJsonAsync("/api/v1/utilizadores", novo);
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        Assert.Equal(PerfilUtilizador.Inspector, (await r.Content.ReadFromJsonAsync<UtilizadorResponse>(Json))!.Perfil);
        (await EntrarAsync("inspector@nossa.ao", PalavraPasse)).EnsureSuccessStatusCode();

        var cliente = await gestor.PostAsJsonAsync("/api/v1/utilizadores", novo with { });
        Assert.Equal(HttpStatusCode.BadRequest, (await gestor.PostAsJsonAsync("/api/v1/utilizadores",
            new { email = "c@nossa.ao", nomeCompleto = "Cliente", perfil = "Cliente", palavraPasse = PalavraPasse })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, cliente.StatusCode); // email repetido
    }

    [Fact]
    public async Task Bloquear_ImpedeAEntrada_ComMotivoEAuditoria()
    {
        await CriarContaAsync(PerfilUtilizador.Gestor, "gestor@nossa.ao");
        var alvo = await CriarContaAsync(PerfilUtilizador.Operador, "op@nossa.ao");
        var gestor = await SessaoAsync("gestor@nossa.ao");

        Assert.Equal(HttpStatusCode.BadRequest,
            (await gestor.PutAsJsonAsync($"/api/v1/utilizadores/{alvo.Id}/estado", new { estado = "Bloqueado", motivo = "" })).StatusCode);
        var r = await gestor.PutAsJsonAsync($"/api/v1/utilizadores/{alvo.Id}/estado", new { estado = "Bloqueado", motivo = "Saiu da equipa." });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);

        var entrada = await EntrarAsync("op@nossa.ao", PalavraPasse);
        Assert.Equal(HttpStatusCode.Unauthorized, entrada.StatusCode);
        Assert.Equal("CONTA_INACTIVA", await CodigoAsync(entrada));
        // Com a palavra-passe errada continua a ser CREDENCIAIS_INVALIDAS (não revela o estado).
        Assert.Equal(ContaServiceCodigos.CredenciaisInvalidas, await CodigoAsync(await EntrarAsync("op@nossa.ao", "errada-errada-errada")));
        Assert.True(await NaBaseAsync(db => db.RegistosAuditoria.AnyAsync(a => a.EntidadeId == alvo.Id && a.Accao == "EstadoUtilizadorAlterado")));
    }

    [Fact]
    public async Task AlterarPalavraPasse_AntigaDeixaDeValer()
    {
        await CriarContaAsync(PerfilUtilizador.Operador, "op@nossa.ao");
        var http = await SessaoAsync("op@nossa.ao");
        var nova = "feijao-com-mandioca-9";
        Assert.Equal(HttpStatusCode.BadRequest, (await http.PostAsJsonAsync("/api/v1/auth/alterar-palavra-passe",
            new { palavraPasseActual = "errada-errada-1", palavraPasseNova = nova })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await http.PostAsJsonAsync("/api/v1/auth/alterar-palavra-passe",
            new { palavraPasseActual = PalavraPasse, palavraPasseNova = nova })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await EntrarAsync("op@nossa.ao", PalavraPasse)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await EntrarAsync("op@nossa.ao", nova)).StatusCode);
    }

    [Fact]
    public async Task Semeador_EmTestes_GestorEUmUtilizadorDemoPorPerfil()
    {
        _ = _factory.CreateClient();
        var emails = await NaBaseAsync(db => db.Utilizadores.Select(u => u.Email).ToListAsync());
        Assert.Contains(SemeadorContas.EmailGestorDesenvolvimento, emails);
        foreach (var perfil in Enum.GetValues<PerfilUtilizador>())
            Assert.Contains($"{perfil.ToString().ToLowerInvariant()}@{SemeadorContas.DominioDemo}", emails);
        var cliente = await NaBaseAsync(db => db.Utilizadores.SingleAsync(u => u.Perfil == PerfilUtilizador.Cliente && u.Email.EndsWith(SemeadorContas.DominioDemo)));
        Assert.NotNull(cliente.AgricultorId);
    }
}

/// <summary>Em produção sem configuração o semeador não cria ninguém e o arranque não falha.</summary>
public class ContasProducaoTests : IAsyncLifetime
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
    public async Task SemConfiguracao_NaoCriaContas()
    {
        var http = _factory.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/health")).StatusCode);
        using var s = _factory.Services.CreateScope();
        Assert.False(await s.ServiceProvider.GetRequiredService<AppDbContext>().Utilizadores.AnyAsync());
    }
}

internal static class ContaServiceCodigos
{
    public const string CredenciaisInvalidas = CadeLabs.Application.Services.ContaService.CredenciaisInvalidas;
    public const string RegistoIndisponivel = CadeLabs.Application.Services.ContaService.RegistoIndisponivel;
}
