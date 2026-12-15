using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Seguranca;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;
using CadeLabs.Domain.ValueObjects;
using CadeLabs.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace CadeLabs.Tests;

/// <summary>
/// P13b, bloco 4: autorização por objecto. O Cliente B não chega a nenhum recurso do Cliente A (404, não 403);
/// Gestor e Operador chegam a tudo; o Inspector a nada (ainda sem missões).
/// </summary>
public class AcessoDadosTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private readonly ApiFactory _factory = new();
    private Dados _a = null!;
    private Dados _b = null!;

    private sealed record Dados(Guid Agricultor, Guid Fazenda, Guid Parcela, Guid Apolice, Guid Indemnizacao, Guid Caso, Guid Notificacao);

    public async Task InitializeAsync()
    {
        await _factory.SemearAsync();
        _a = await SemearAsync("A");
        _b = await SemearAsync("B");
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    private async Task<Dados> SemearAsync(string s)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var agricultor = new Agricultor { Nome = $"Cliente {s}", Email = $"{s}@acesso.ao", Nif = $"NIFACESSO{s}" };
        var fazenda = new Fazenda
        {
            Nome = $"Fazenda {s}", AgricultorId = agricultor.Id, AreaHectares = 1,
            Localizacao = new Localizacao { Provincia = Provincia.Huila, Municipio = "Lubango" }
        };
        var parcela = new Parcela { Nome = $"Parcela {s}", FazendaId = fazenda.Id, AreaHectares = 1, Cultura = Cultura.Milho };
        var apolice = new Apolice { Numero = $"AP-ACESSO-{s}", ParcelaId = parcela.Id, Estado = EstadoApolice.Activa };
        var indemnizacao = new Indemnizacao { ApoliceId = apolice.Id, Estado = EstadoIndemnizacao.Calculada, Explicacao = "teste" };
        var caso = new Caso
        {
            Numero = $"PR-ACESSO-{s}", Tipo = TipoCaso.Reclamacao, Origem = OrigemCaso.Agricultor, AgricultorId = agricultor.Id,
            Assunto = "Assunto", Descricao = "Descrição"
        };
        var notificacao = new Notificacao { AgricultorId = agricultor.Id, Tipo = TipoNotificacao.Caso, Titulo = "T", Mensagem = "M" };
        db.AddRange(agricultor, fazenda, parcela, apolice, indemnizacao, caso, notificacao);
        await db.SaveChangesAsync();
        return new Dados(agricultor.Id, fazenda.Id, parcela.Id, apolice.Id, indemnizacao.Id, caso.Id, notificacao.Id);
    }

    private async Task<HttpClient> ComTokenAsync(PerfilUtilizador perfil, Guid? agricultorId = null)
    {
        var http = _factory.CreateClient();
        var r = await http.PostAsJsonAsync("/api/v1/auth/token", new PedidoTokenRequest($"t-{perfil}", perfil, agricultorId, null), Json);
        r.EnsureSuccessStatusCode();
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (await r.Content.ReadFromJsonAsync<TokenResponse>(Json))!.Token);
        return http;
    }

    /// <summary>Endpoints com id que o perfil Cliente alcança (política PodeVerDadosProprios).</summary>
    public static TheoryData<string> EndpointsComId => new()
    {
        "GET apolices/{apolice}",
        "GET apolices/{apolice}/explicacao",
        "GET casos/{caso}",
        "POST casos/{caso}/mensagens",
        "POST notificacoes/{notificacao}/lida",
        "POST casos"
    };

    private HttpRequestMessage Pedido(string modelo, Dados d)
    {
        var partes = modelo.Split(' ');
        var url = "/api/v1/" + partes[1].Replace("{apolice}", d.Apolice.ToString()).Replace("{caso}", d.Caso.ToString())
            .Replace("{notificacao}", d.Notificacao.ToString());
        var pedido = new HttpRequestMessage(new HttpMethod(partes[0]), url);
        if (modelo.EndsWith("/mensagens"))
            pedido.Content = JsonContent.Create(new { texto = "Olá, tenho uma dúvida." });
        else if (modelo == "POST casos")
            pedido.Content = JsonContent.Create(new { agricultorId = d.Agricultor, assunto = "Assunto", descricao = "Descrição longa" });
        return pedido;
    }

    [Theory]
    [MemberData(nameof(EndpointsComId))]
    public async Task ClienteB_NaoVeORecursoDoClienteA_404(string endpoint)
    {
        var clienteB = await ComTokenAsync(PerfilUtilizador.Cliente, _b.Agricultor);
        var r = await clienteB.SendAsync(Pedido(endpoint, _a));
        Assert.Equal(HttpStatusCode.NotFound, r.StatusCode);
    }

    [Theory]
    [MemberData(nameof(EndpointsComId))]
    public async Task ClienteA_PassaAVerificacaoNosSeus(string endpoint)
    {
        var clienteA = await ComTokenAsync(PerfilUtilizador.Cliente, _a.Agricultor);
        var r = await clienteA.SendAsync(Pedido(endpoint, _a));
        Assert.NotEqual(HttpStatusCode.NotFound, r.StatusCode);
        Assert.NotEqual(HttpStatusCode.Forbidden, r.StatusCode);
    }

    [Fact]
    public async Task Matriz_401_403_404_PorPerfil()
    {
        var url = $"/api/v1/apolices/{_a.Apolice}";
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await (await ComTokenAsync(PerfilUtilizador.Inspector)).GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await (await ComTokenAsync(PerfilUtilizador.Cliente, _b.Agricultor)).GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await (await ComTokenAsync(PerfilUtilizador.Cliente, _a.Agricultor)).GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await (await ComTokenAsync(PerfilUtilizador.Gestor)).GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await (await ComTokenAsync(PerfilUtilizador.Operador)).GetAsync(url)).StatusCode);
    }

    private IAcessoDadosService Servico(IServiceScope scope, PerfilActor perfil, Guid? agricultorId) => new AcessoDadosService(
        new ActorContext { Perfil = perfil, AgricultorId = agricultorId },
        scope.ServiceProvider.GetRequiredService<IApoliceRepository>(),
        scope.ServiceProvider.GetRequiredService<IParcelaRepository>(),
        scope.ServiceProvider.GetRequiredService<IFazendaRepository>(),
        scope.ServiceProvider.GetRequiredService<IIndemnizacaoRepository>(),
        scope.ServiceProvider.GetRequiredService<ICasoRepository>(),
        scope.ServiceProvider.GetRequiredService<INotificacaoRepository>());

    private Guid Id(RecursoProtegido r, Dados d) => r switch
    {
        RecursoProtegido.Agricultor => d.Agricultor,
        RecursoProtegido.Fazenda => d.Fazenda,
        RecursoProtegido.Parcela => d.Parcela,
        RecursoProtegido.Apolice or RecursoProtegido.Explicacao => d.Apolice,
        RecursoProtegido.Indemnizacao => d.Indemnizacao,
        RecursoProtegido.Caso => d.Caso,
        _ => d.Notificacao
    };

    /// <summary>Todos os tipos de recurso, no serviço único (também os que o Cliente não alcança pela política).</summary>
    [Fact]
    public async Task Servico_TodosOsRecursos_PorPerfil()
    {
        using var scope = _factory.Services.CreateScope();
        foreach (var recurso in Enum.GetValues<RecursoProtegido>())
        {
            var id = Id(recurso, _a);
            await Servico(scope, PerfilActor.Agricultor, _a.Agricultor).ExigirAsync(recurso, id, default);
            await Assert.ThrowsAsync<NotFoundException>(() => Servico(scope, PerfilActor.Agricultor, _b.Agricultor).ExigirAsync(recurso, id, default));
            await Assert.ThrowsAsync<NotFoundException>(() => Servico(scope, PerfilActor.Agricultor, null).ExigirAsync(recurso, id, default));
            await Assert.ThrowsAsync<NotFoundException>(() => Servico(scope, PerfilActor.Inspector, null).ExigirAsync(recurso, id, default));
            await Servico(scope, PerfilActor.Gestor, null).ExigirAsync(recurso, id, default);
            await Servico(scope, PerfilActor.Operador, null).ExigirAsync(recurso, id, default);
            // Recurso inexistente para o Cliente: o mesmo 404.
            await Assert.ThrowsAsync<NotFoundException>(() => Servico(scope, PerfilActor.Agricultor, _a.Agricultor).ExigirAsync(recurso, Guid.NewGuid(), default));
        }
    }
}
