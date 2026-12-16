using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Domain.Enums;
using CadeLabs.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CadeLabs.Tests;

/// <summary>Fecho T7: /catalogos, proximasAccoes e ecrãs agregados (perfis, 404 alheio, secções por perfil).</summary>
public class FechoContratoFrontTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions Json = FechoUtilizadoresCarteiraTests.Json;
    private readonly ApiFactory _factory = new();

    public async Task InitializeAsync()
    {
        await _factory.SemearAsync();
        await CoberturaTeste.EstacaoHuilaAsync(_factory);
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    private HttpClient Como(string perfil, Guid? agricultorId = null)
    {
        var http = _factory.CreateClient();
        http.DefaultRequestHeaders.Add("X-Demo-Perfil", perfil);
        if (agricultorId is { } a) http.DefaultRequestHeaders.Add("X-Demo-AgricultorId", a.ToString());
        return http;
    }

    private async Task<(DemoFluxoResponse Fluxo, Guid AgricultorId)> FluxoSecaAsync()
    {
        var r = await Como("Gestor").PostAsync("/api/v1/demo/fluxo/Seca", null);
        Assert.True(r.StatusCode == HttpStatusCode.OK, await r.Content.ReadAsStringAsync());
        var fluxo = (await r.Content.ReadFromJsonAsync<DemoFluxoResponse>(Json))!;
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var parcela = await db.Parcelas.SingleAsync(p => p.Id == fluxo.Apolice.ParcelaId);
        var agricultor = (await db.Fazendas.SingleAsync(f => f.Id == parcela.FazendaId)).AgricultorId;
        return (fluxo, agricultor);
    }

    [Fact]
    public async Task Catalogos_PublicoComETagE304()
    {
        var http = _factory.CreateClient();
        var r = await http.GetAsync("/api/v1/catalogos");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.True(r.Headers.CacheControl!.Public);
        var cat = (await r.Content.ReadFromJsonAsync<CatalogosResponse>(Json))!;
        var missao = cat.Catalogos["estadoMissao"];
        Assert.Equal(["Atribuida", "EmCurso", "Concluida", "Cancelada"], missao.Select(i => i.Codigo));
        Assert.Equal([1, 2, 3, 4], missao.Select(i => i.Ordem));
        Assert.Equal("erro", missao.Single(i => i.Codigo == "Cancelada").CorToken);
        Assert.Equal("so_grelha", cat.Catalogos["estadoCobertura"].Single(i => i.Codigo == "SoGrelha").CorToken);
        Assert.Equal("Huíla", cat.Catalogos["provincia"].Single(i => i.Codigo == "Huila").Rotulo);

        var pedido = new HttpRequestMessage(HttpMethod.Get, "/api/v1/catalogos");
        pedido.Headers.TryAddWithoutValidation("If-None-Match", r.Headers.ETag!.Tag);
        Assert.Equal(HttpStatusCode.NotModified, (await http.SendAsync(pedido)).StatusCode);
    }

    [Fact]
    public async Task ProximasAccoes_PorEstadoPerfilEPropriedade()
    {
        var (fluxo, agricultor) = await FluxoSecaAsync();
        // Proposta emitida: já não há acções.
        var proposta = (await Como("Cliente", agricultor).GetFromJsonAsync<PropostaResponse>($"/api/v1/propostas/{fluxo.Proposta.Id}", Json))!;
        Assert.Empty(proposta.ProximasAccoes);
        // Apólice activa: o Cliente vê a explicação; o Operador também pode pedir vistoria.
        var paraCliente = (await Como("Cliente", agricultor).GetFromJsonAsync<ApoliceResponse>($"/api/v1/apolices/{fluxo.Apolice.Id}", Json))!;
        Assert.Equal(["explicacao"], paraCliente.ProximasAccoes.Select(a => a.Accao));
        var paraOperador = (await Como("Operador").GetFromJsonAsync<ApoliceResponse>($"/api/v1/apolices/{fluxo.Apolice.Id}", Json))!;
        Assert.Contains(paraOperador.ProximasAccoes, a => a.Accao == "criarMissao" && a.Metodo == "POST" && a.Href == "/api/v1/missoes");
        // Evento pago: nada a fazer.
        var evento = (await Como("Operador").GetFromJsonAsync<EventoSinistroResponse>($"/api/v1/eventos/{fluxo.Evento.Id}", Json))!;
        Assert.Empty(evento.ProximasAccoes);
    }

    [Fact]
    public async Task ProximasAccoes_EventoEmRevisao_SoOperadorDecide()
    {
        var r = await Como("Gestor").PostAsync("/api/v1/demo/fluxo/Divergencia", null);
        var div = (await r.Content.ReadFromJsonAsync<DemoFluxoResponse>(Json))!;
        Assert.Equal(EstadoEventoSinistro.EmRevisao, div.Evento.Estado);
        var gestor = (await Como("Gestor").GetFromJsonAsync<EventoSinistroResponse>($"/api/v1/eventos/{div.Evento.Id}", Json))!;
        Assert.Empty(gestor.ProximasAccoes);
        var operador = (await Como("Operador").GetFromJsonAsync<EventoSinistroResponse>($"/api/v1/eventos/{div.Evento.Id}", Json))!;
        Assert.Equal(["decidir"], operador.ProximasAccoes.Select(a => a.Accao));
    }

    [Fact]
    public async Task EcraApolice_ClienteVeASua_SemSeccoesDaCarteira_AlheiaDa404()
    {
        var (fluxo, agricultor) = await FluxoSecaAsync();
        var url = $"/api/v1/ecras/apolice/{fluxo.Apolice.Id}";
        var cliente = await Como("Cliente", agricultor).GetAsync(url);
        var corpo = await cliente.Content.ReadAsStringAsync();
        Assert.True(cliente.StatusCode == HttpStatusCode.OK, corpo);
        var ecra = JsonSerializer.Deserialize<EcraApoliceResponse>(corpo, Json)!;
        Assert.Equal(fluxo.Proposta.Id, ecra.Proposta!.Id);
        Assert.Null(ecra.Eventos);
        Assert.Null(ecra.Pagamentos.Indemnizacoes);
        Assert.NotNull(ecra.Pagamentos.Premio);
        Assert.Contains(ecra.Avisos, a => a.StartsWith("PARAMETRO_ILUSTRATIVO"));

        var gestor = (await Como("Gestor").GetFromJsonAsync<EcraApoliceResponse>(url, Json))!;
        Assert.Contains(gestor.Eventos!, e => e.Id == fluxo.Evento.Id);
        Assert.NotNull(gestor.Pagamentos.Indemnizacoes);

        Assert.Equal(HttpStatusCode.NotFound, (await Como("Cliente", Guid.NewGuid()).GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Como("Gestor").GetAsync($"/api/v1/ecras/apolice/{Guid.NewGuid()}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Inspector").GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task EcraPainelGestor_SoCarteira()
    {
        await FluxoSecaAsync();
        var r = await Como("Gestor").GetAsync("/api/v1/ecras/painel-gestor");
        var corpo = await r.Content.ReadAsStringAsync();
        Assert.True(r.StatusCode == HttpStatusCode.OK, corpo);
        var painel = JsonSerializer.Deserialize<EcraPainelGestorResponse>(corpo, Json)!;
        Assert.Equal(21, painel.Cobertura.Provincias.Count);
        Assert.True(painel.ParametrosPendentes.Total > 0);
        Assert.NotEmpty(painel.AvisosParametrosIlustrativos);
        Assert.Equal(HttpStatusCode.OK, (await Como("Operador").GetAsync("/api/v1/ecras/painel-gestor")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Cliente", Guid.NewGuid()).GetAsync("/api/v1/ecras/painel-gestor")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Inspector").GetAsync("/api/v1/ecras/painel-gestor")).StatusCode);
    }
}
