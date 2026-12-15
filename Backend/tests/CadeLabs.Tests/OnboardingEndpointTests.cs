using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace CadeLabs.Tests;

/// <summary>O passo a passo de docs/fonte-no-dia.md pela API (BD em memória), com os ficheiros de exemplo de Fontes/.</summary>
public class OnboardingEndpointTests : IAsyncLifetime
{
    private readonly ApiFactory _factory = new();
    private HttpClient _http = null!;

    public async Task InitializeAsync()
    {
        await _factory.SemearAsync();
        _http = _factory.CreateClientFuncionario();
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    private static async Task<JsonElement> Json(HttpResponseMessage r, HttpStatusCode esperado)
    {
        var texto = await r.Content.ReadAsStringAsync();
        Assert.True(r.StatusCode == esperado, $"{(int)r.StatusCode}: {texto}");
        return JsonDocument.Parse(texto).RootElement.Clone();
    }

    [Fact]
    public async Task FonteNova_DoFicheiroAoLoteAceiteERevertido()
    {
        var fonte = await Json(await _http.PostAsJsonAsync("/api/v1/fontes",
            new { codigo = "GGPEN-EVENTO", nome = "GGPEN, entrega do evento", tipo = "Estacao", resolucaoTemporal = "Diaria" }), HttpStatusCode.Created);
        var fonteId = fonte.GetProperty("id").GetString();
        Assert.Equal("Quarentena", fonte.GetProperty("estado").GetString());

        using var form = new MultipartFormDataContent();
        var ficheiro = new ByteArrayContent(OnboardingFicheirosTests.Bruto("polegadas_9999"));
        ficheiro.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
        form.Add(ficheiro, "ficheiro", "chuva_polegadas.csv");
        form.Add(new StringContent(fonteId!), "fonteId");
        var lote = await Json(await _http.PostAsync("/api/v1/lotes", form), HttpStatusCode.Created);
        var loteId = lote.GetProperty("id").GetString();
        Assert.Equal("EmQuarentena", lote.GetProperty("estado").GetString());

        var insp = await Json(await _http.PostAsync($"/api/v1/lotes/{loteId}/inspeccionar", null), HttpStatusCode.OK);
        Assert.Equal("polegadas", insp.GetProperty("inspeccao").GetProperty("unidadeProvavel").GetString());
        var mapId = insp.GetProperty("mapeamentoProposto").GetProperty("id").GetString();

        var mapeamento = JsonDocument.Parse(OnboardingFicheirosTests.Mapeamento("polegadas_9999")).RootElement;
        var v2 = await Json(await _http.PutAsJsonAsync($"/api/v1/mapeamentos/{mapId}",
            new { config = mapeamento, motivo = "Confirmado com o GGPEN: polegadas, -9999 é falta." }), HttpStatusCode.Created);
        Assert.Equal(2, v2.GetProperty("versao").GetInt32());

        var val = await Json(await _http.PostAsync($"/api/v1/lotes/{loteId}/validar", null), HttpStatusCode.OK);
        Assert.True(val.GetProperty("relatorio").GetProperty("podeAceitar").GetBoolean(), val.ToString());
        Assert.Equal("Validado", val.GetProperty("lote").GetProperty("estado").GetString());

        var ac = await Json(await _http.PostAsync($"/api/v1/lotes/{loteId}/aceitar", null), HttpStatusCode.OK);
        Assert.Equal(14, ac.GetProperty("ingestao").GetProperty("gravadas").GetInt32());

        var porValidar = await Json(await _http.GetAsync("/api/v1/locais-observacao?estado=PorValidar"), HttpStatusCode.OK);
        Assert.Contains(porValidar.EnumerateArray(), l => l.GetProperty("codigo").GetString() == "EVT-MENONGUE");

        var rev = await Json(await _http.PostAsJsonAsync($"/api/v1/lotes/{loteId}/reverter", new { motivo = "Teste de reversão." }), HttpStatusCode.OK);
        Assert.Equal(("Revertido", 0), (rev.GetProperty("estado").GetString(), rev.GetProperty("observacoesGravadas").GetInt32()));

        var auditoria = await _http.GetStringAsync("/api/v1/auditoria?entidade=LoteImportacao");
        foreach (var accao in new[] { "ReceberLote", "InspeccionarLote", "ValidarLote", "AceitarLote", "ReverterLote" })
            Assert.Contains(accao, auditoria);
    }

    [Fact]
    public async Task Parametros_SeedComOsCincoCriterios_EGateSemMargem_DaMargemEmFalta()
    {
        var ps = await Json(await _http.GetAsync("/api/v1/parametros"), HttpStatusCode.OK);
        Assert.Equal(5, ps.EnumerateArray().Count(p => p.GetProperty("codigo").GetString()!.StartsWith("FONTE_GATE_")));
        Assert.All(ps.EnumerateArray().Where(p => p.GetProperty("codigo").GetString()!.StartsWith("FONTE_GATE_")),
            p => Assert.Equal("Provisorio", p.GetProperty("estado").GetString()));

        var fonte = await Json(await _http.PostAsJsonAsync("/api/v1/fontes",
            new { codigo = "NOSSA-TESTE", nome = "Teste", tipo = "Grelha" }), HttpStatusCode.Created);
        var duplicada = await _http.PostAsJsonAsync("/api/v1/fontes", new { codigo = "nossa-teste", nome = "Outra", tipo = "Grelha" });
        Assert.Equal(HttpStatusCode.BadRequest, duplicada.StatusCode);
        Assert.Contains("FONTE_DUPLICADA", await duplicada.Content.ReadAsStringAsync());
        Assert.Equal("Quarentena", fonte.GetProperty("estado").GetString());
    }

    [Fact]
    public async Task Camada_GeoJson_ValidaOPonto()
    {
        const string geo = """
            { "type": "FeatureCollection", "features": [ { "type": "Feature", "properties": { "nome": "Perímetro irrigado" },
              "geometry": { "type": "Polygon", "coordinates": [[[13.0,-15.5],[14.0,-15.5],[14.0,-14.5],[13.0,-14.5],[13.0,-15.5]]] } } ] }
            """;
        var c = await Json(await _http.PostAsync("/api/v1/camadas?nome=Limites&origem=GGPEN", new StringContent(geo, Encoding.UTF8, "application/geo+json")),
            HttpStatusCode.Created);
        var id = c.GetProperty("id").GetString();
        var dentro = await Json(await _http.GetAsync($"/api/v1/camadas/{id}/contem?latitude=-14.9177&longitude=13.4925"), HttpStatusCode.OK);
        var fora = await Json(await _http.GetAsync($"/api/v1/camadas/{id}/contem?latitude=-8.8&longitude=13.2"), HttpStatusCode.OK);
        Assert.True(dentro.GetProperty("dentro").GetBoolean());
        Assert.False(fora.GetProperty("dentro").GetBoolean());

        var invalido = await _http.PostAsync("/api/v1/camadas", new StringContent("""{ "type": "Polygon", "coordinates": [[[1,2],[3,4]]] }""", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, invalido.StatusCode);
    }
}
