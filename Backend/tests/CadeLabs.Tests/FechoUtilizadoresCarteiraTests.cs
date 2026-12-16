using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Tests;

/// <summary>Fecho T1 (listagem de utilizadores) e T2 (o Cliente gere a sua carteira).</summary>
public class FechoUtilizadoresCarteiraTests : IAsyncLifetime
{
    internal static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private readonly ApiFactory _factory = new();

    public async Task InitializeAsync() => await _factory.SemearAsync();
    public async Task DisposeAsync() => await _factory.DisposeAsync();

    private HttpClient Como(string perfil, Guid? agricultorId = null, string? sub = null)
    {
        var http = _factory.CreateClient();
        http.DefaultRequestHeaders.Add("X-Demo-Perfil", perfil);
        if (agricultorId is { } a) http.DefaultRequestHeaders.Add("X-Demo-AgricultorId", a.ToString());
        if (sub is not null) http.DefaultRequestHeaders.Add("X-Demo-Utilizador", sub);
        return http;
    }

    // ---------- T1 ----------

    [Fact]
    public async Task Utilizadores_GestorListaComFiltrosEPaginacao_SemSegredos()
    {
        var gestor = Como("Gestor");
        foreach (var (email, perfil) in new[] { ("op.um@nossa.ao", "Operador"), ("op.dois@nossa.ao", "Operador"), ("insp@nossa.ao", "Inspector") })
        {
            var c = await gestor.PostAsJsonAsync("/api/v1/utilizadores",
                new { email, nomeCompleto = $"Pessoa {perfil}", perfil, palavraPasse = "Uma-Senha-Longa-2026" });
            Assert.Equal(HttpStatusCode.Created, c.StatusCode);
        }

        var r = await gestor.GetAsync("/api/v1/utilizadores?perfil=Operador&pesquisa=op.&tamanho=1&pagina=2");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var corpo = await r.Content.ReadAsStringAsync();
        var pagina = JsonSerializer.Deserialize<PaginaNumeradaResponse<UtilizadorResponse>>(corpo, Json)!;
        Assert.Equal((2, 1, 2), (pagina.Pagina, pagina.Tamanho, pagina.Total));
        Assert.Single(pagina.Itens);
        Assert.All(pagina.Itens, u => Assert.Equal(PerfilUtilizador.Operador, u.Perfil));
        foreach (var proibido in new[] { "hash", "password", "palavraPasse", "token", "telefone", "nif" })
            Assert.DoesNotContain(proibido, corpo, StringComparison.OrdinalIgnoreCase);

        var pesquisa = (await gestor.GetFromJsonAsync<PaginaNumeradaResponse<UtilizadorResponse>>("/api/v1/utilizadores?pesquisa=INSP@NOSSA", Json))!;
        var inspector = Assert.Single(pesquisa.Itens);
        var um = (await gestor.GetFromJsonAsync<UtilizadorResponse>($"/api/v1/utilizadores/{inspector.Id}", Json))!;
        Assert.Equal("insp@nossa.ao", um.Email);
        Assert.Equal(HttpStatusCode.NotFound, (await gestor.GetAsync($"/api/v1/utilizadores/{Guid.NewGuid()}")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await gestor.GetAsync("/api/v1/utilizadores?tamanho=101")).StatusCode);
    }

    [Theory]
    [InlineData("Cliente")]
    [InlineData("Operador")]
    [InlineData("Inspector")]
    public async Task Utilizadores_OutrosPerfis403(string perfil)
    {
        Assert.Equal(HttpStatusCode.Forbidden, (await Como(perfil, Guid.NewGuid()).GetAsync("/api/v1/utilizadores")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Como(perfil, Guid.NewGuid()).GetAsync($"/api/v1/utilizadores/{Guid.NewGuid()}")).StatusCode);
    }

    [Fact]
    public async Task Utilizadores_SemToken401() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync("/api/v1/utilizadores")).StatusCode);

    // ---------- T2 ----------

    private async Task<Guid> AgricultorAsync(string nome, string nif)
    {
        var r = await Como("Gestor").PostAsJsonAsync("/api/v1/agricultores",
            new { nome, email = $"{nif}@exemplo.ao", nif, telefone = "923000000" });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        return (await r.Content.ReadFromJsonAsync<AgricultorResponse>(Json))!.Id;
    }

    private static object Fazenda(Guid agricultorId, string nome, decimal ha) => new
    {
        agricultorId, nome, areaHectares = ha,
        localizacao = new { provincia = "Huila", municipio = "Lubango", latitude = -14.9, longitude = 13.5, origem = "Gps" }
    };

    private static async Task<FazendaResponse> CriarFazendaAsync(HttpClient http, Guid agricultorId, string nome, decimal ha)
    {
        var r = await http.PostAsJsonAsync("/api/v1/fazendas", Fazenda(agricultorId, nome, ha));
        Assert.True(r.StatusCode == HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<FazendaResponse>(Json))!;
    }

    [Fact]
    public async Task Carteira_ClienteSoChegaAsSuas_EAgricultorDoCorpoIgnorado()
    {
        var a = await AgricultorAsync("Ana A", "001000001LA001");
        var b = await AgricultorAsync("Bento B", "001000002LA002");
        var clienteA = Como("Cliente", a);
        var clienteB = Como("Cliente", b);

        // O A tenta criar em nome do B: fica dele.
        var fa = await CriarFazendaAsync(clienteA, b, "Lavra da Ana", 10m);
        Assert.Equal(a, fa.AgricultorId);
        var fb = await CriarFazendaAsync(clienteB, b, "Lavra do Bento", 10m);

        Assert.Equal(HttpStatusCode.NotFound, (await clienteA.GetAsync($"/api/v1/fazendas/{fb.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await clienteA.PutAsJsonAsync($"/api/v1/fazendas/{fb.Id}", new { nome = "Roubada" })).StatusCode);
        var listaA = (await clienteA.GetFromJsonAsync<List<FazendaResponse>>("/api/v1/fazendas", Json))!;
        Assert.Equal([fa.Id], listaA.Select(f => f.Id));

        // Parcela na fazenda do B: 404. Na sua: criada; editar a do B: 404.
        var naAlheia = await clienteA.PostAsJsonAsync("/api/v1/parcelas", new { fazendaId = fb.Id, nome = "P", cultura = "Milho", areaHectares = 1m });
        Assert.Equal(HttpStatusCode.NotFound, naAlheia.StatusCode);
        var pa = await clienteA.PostAsJsonAsync("/api/v1/parcelas", new { fazendaId = fa.Id, nome = "P1", cultura = "Milho", areaHectares = 6m });
        Assert.Equal(HttpStatusCode.Created, pa.StatusCode);
        var pb = await clienteB.PostAsJsonAsync("/api/v1/parcelas", new { fazendaId = fb.Id, nome = "P1", cultura = "Milho", areaHectares = 2m });
        var parcelaB = (await pb.Content.ReadFromJsonAsync<ParcelaResponse>(Json))!;
        Assert.Equal(HttpStatusCode.NotFound, (await clienteA.PutAsJsonAsync($"/api/v1/parcelas/{parcelaB.Id}", new { nome = "X" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await clienteA.GetAsync($"/api/v1/parcelas/{parcelaB.Id}/culturas")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await clienteA.GetAsync($"/api/v1/parcelas?fazendaId={fb.Id}")).StatusCode);
        var parcelasA = (await clienteA.GetFromJsonAsync<List<ParcelaResponse>>("/api/v1/parcelas", Json))!;
        Assert.Equal(["P1"], parcelasA.Select(p => p.Nome));
        Assert.All(parcelasA, p => Assert.Equal(fa.Id, p.FazendaId));

        // Soma das áreas: 6 + 5 > 10.
        var excede = await clienteA.PostAsJsonAsync("/api/v1/parcelas", new { fazendaId = fa.Id, nome = "P2", cultura = "Milho", areaHectares = 5m });
        Assert.Equal(HttpStatusCode.BadRequest, excede.StatusCode);

        // Gestor continua a ver tudo.
        Assert.Equal(HttpStatusCode.OK, (await Como("Gestor").GetAsync($"/api/v1/fazendas/{fb.Id}")).StatusCode);
    }

    [Fact]
    public async Task Carteira_Inspector403_SemToken401_ClienteSemAgricultores()
    {
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Inspector").GetAsync("/api/v1/fazendas")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Inspector").PostAsJsonAsync("/api/v1/parcelas", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync("/api/v1/parcelas")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Cliente", Guid.NewGuid()).GetAsync("/api/v1/agricultores")).StatusCode);
    }
}
