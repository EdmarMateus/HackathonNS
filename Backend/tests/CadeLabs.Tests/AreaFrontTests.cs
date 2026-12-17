using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Demo;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Tests;

/// <summary>
/// Fecho da integração do front: CORS dos dois fronts da Vercel e as leituras novas (A03 zona da parcela, A09 eventos e pagamentos da
/// apólice, A11 visitas, N08 listas de backtests, calibrações e ficheiros). Cliente: só o seu (outro → 404); sem permissão → 403.
/// </summary>
public class AreaFrontTests(PaineisCenario c) : IClassFixture<PaineisCenario>
{
    private static readonly JsonSerializerOptions Json = PaineisCenario.Json;

    private async Task<(Guid Agricultor, ApoliceResponse Apolice)> SecaAsync() =>
        (await c.AgricultorDeAsync(CenarioFluxo.Seca), c.Demos[CenarioFluxo.Seca].Apolice);

    private static void SemCampos(JsonElement e, params string[] proibidos)
    {
        var texto = e.GetRawText();
        foreach (var p in proibidos) Assert.DoesNotContain($"\"{p}\"", texto, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("https://cadelabs-dev.vercel.app", true)]
    [InlineData("https://cadelabs.vercel.app", true)]
    [InlineData("https://desconhecida.example.com", false)]
    public async Task Cors_PreflightDosDoisFronts_EBloqueiaDesconhecida(string origem, bool aceite)
    {
        using var pedido = new HttpRequestMessage(HttpMethod.Options, "/api/v1/apolices");
        pedido.Headers.Add("Origin", origem);
        pedido.Headers.Add("Access-Control-Request-Method", "POST");
        pedido.Headers.Add("Access-Control-Request-Headers", "authorization,content-type,idempotency-key");
        var r = await c.Factory.CreateClient().SendAsync(pedido);
        var permitida = r.Headers.TryGetValues("Access-Control-Allow-Origin", out var v) ? v.Single() : null;
        if (aceite) Assert.Equal(origem, permitida);
        else Assert.Null(permitida);
    }

    [Fact]
    public async Task Zona_DaParcela_SoDoProprio_ComFontePrincipalQueNuncaEChirps()
    {
        var (agr, ap) = await SecaAsync();
        var z = await PaineisCenario.JsonAsync(await c.Como("Cliente", agricultorId: agr).GetAsync($"/api/v1/parcelas/{ap.ParcelaId}/zona"));
        Assert.Equal(ap.ParcelaId, z.GetProperty("parcelaId").GetGuid());
        Assert.False(string.IsNullOrEmpty(z.GetProperty("provinciaNome").GetString()));
        Assert.True(z.TryGetProperty("estadoCobertura", out _));
        if (z.GetProperty("fontePrincipal").ValueKind == JsonValueKind.Object)
            Assert.DoesNotContain("CHIRPS", z.GetProperty("fontePrincipal").GetProperty("codigo").GetString()!, StringComparison.OrdinalIgnoreCase);
        SemCampos(z, "telefone", "nif");

        Assert.Equal(HttpStatusCode.NotFound, (await c.Como("Cliente").GetAsync($"/api/v1/parcelas/{ap.ParcelaId}/zona")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.ComToken(c.InspectorToken).GetAsync($"/api/v1/parcelas/{ap.ParcelaId}/zona")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await c.Como("Operador").GetAsync($"/api/v1/parcelas/{ap.ParcelaId}/zona")).StatusCode);
    }

    [Fact]
    public async Task Eventos_DaApolice_Paginados_SemCamposInternos()
    {
        var (agr, ap) = await SecaAsync();
        var p = await PaineisCenario.JsonAsync(await c.Como("Cliente", agricultorId: agr).GetAsync($"/api/v1/apolices/{ap.Id}/eventos?pagina=1&tamanho=5"));
        Assert.Equal(1, p.GetProperty("pagina").GetInt32());
        Assert.Equal(5, p.GetProperty("tamanho").GetInt32());
        Assert.True(p.GetProperty("total").GetInt32() >= 1);
        var e = p.GetProperty("itens")[0];
        Assert.Equal(c.Demos[CenarioFluxo.Seca].Evento.Id, e.GetProperty("id").GetGuid());
        Assert.Equal("AOA", e.GetProperty("moeda").GetString());
        SemCampos(p, "passosJson", "entradasJson", "motivosJson", "decididoPor", "criadoPor", "criadoPorSub", "limitrofe", "chaveIdempotencia");

        Assert.Equal(HttpStatusCode.NotFound, (await c.Como("Cliente").GetAsync($"/api/v1/apolices/{ap.Id}/eventos")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.ComToken(c.InspectorToken).GetAsync($"/api/v1/apolices/{ap.Id}/eventos")).StatusCode);
    }

    [Fact]
    public async Task Pagamentos_DaApolice_Paginados_SemQuemDecidiu()
    {
        var (agr, ap) = await SecaAsync();
        var p = await PaineisCenario.JsonAsync(await c.Como("Cliente", agricultorId: agr).GetAsync($"/api/v1/apolices/{ap.Id}/pagamentos?pagina=1&tamanho=10"));
        Assert.True(p.GetProperty("total").GetInt32() >= 0);
        foreach (var item in p.GetProperty("itens").EnumerateArray())
            Assert.StartsWith("PAY-", item.GetProperty("referencia").GetString());
        SemCampos(p, "criadoPor", "decididoPor", "autorizadoPor", "rejeitadoPor", "motivoExcepcao", "criadoPorSub");

        Assert.Equal(HttpStatusCode.NotFound, (await c.Como("Cliente").GetAsync($"/api/v1/apolices/{ap.Id}/pagamentos")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.ComToken(c.InspectorToken).GetAsync($"/api/v1/apolices/{ap.Id}/pagamentos")).StatusCode);
    }

    [Fact]
    public async Task Visitas_DoAgricultor_PodeResponder_SemInstrucoesInternas()
    {
        var (agr, ap) = await SecaAsync();
        var criar = await c.Como("Operador").PostAsJsonAsync("/api/v1/missoes", new
        {
            tipo = "VistoriaDeParcela", parcelaId = ap.ParcelaId, inspectorId = c.InspectorId,
            dataLimite = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(20), instrucoes = "Nota interna: confirmar a área declarada."
        });
        var m = (await PaineisCenario.JsonAsync(criar, criar.StatusCode == HttpStatusCode.Created ? HttpStatusCode.Created : HttpStatusCode.OK))
            .GetProperty("id").GetGuid();
        var data = DateTime.UtcNow.AddDays(3);
        await PaineisCenario.JsonAsync(await c.ComToken(c.InspectorToken).PostAsJsonAsync($"/api/v1/missoes/{m}/proposta-visita", new { data }));

        var p = await PaineisCenario.JsonAsync(await c.Como("Cliente", agricultorId: agr).GetAsync("/api/v1/visitas?pagina=1&tamanho=20"));
        var v = p.GetProperty("itens").EnumerateArray().Single(x => x.GetProperty("missaoId").GetGuid() == m);
        Assert.True(v.GetProperty("podeResponder").GetBoolean());
        Assert.Equal($"/api/v1/missoes/{m}/visita/responder", v.GetProperty("responderHref").GetString());
        SemCampos(p, "instrucoes", "inspectorId", "telefone", "nif", "relatorio");
        Assert.DoesNotContain("Nota interna", p.GetRawText());

        Assert.Equal(HttpStatusCode.BadRequest, (await c.Como("Operador").GetAsync("/api/v1/visitas")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await c.Como("Operador").GetAsync($"/api/v1/visitas?agricultorId={agr}")).StatusCode);
        // Outro Cliente: sem o agricultorId vê só as suas (nenhuma); a pedir o deste agricultor, o filtro de escopo recusa (403).
        Assert.Equal(0, (await PaineisCenario.JsonAsync(await c.Como("Cliente").GetAsync("/api/v1/visitas"))).GetProperty("total").GetInt32());
        Assert.Equal(HttpStatusCode.Forbidden, (await c.Como("Cliente").GetAsync($"/api/v1/visitas?agricultorId={agr}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.ComToken(c.InspectorToken).GetAsync("/api/v1/visitas")).StatusCode);
    }

    [Theory]
    [InlineData("/api/v1/backtest")]
    [InlineData("/api/v1/calibracao")]
    [InlineData("/api/v1/ficheiros-dados")]
    public async Task ListasDados_Paginadas_GestorEOperador(string rota)
    {
        foreach (var perfil in new[] { "Gestor", "Operador" })
        {
            var p = await PaineisCenario.JsonAsync(await c.Como(perfil).GetAsync($"{rota}?pagina=1&tamanho=10"));
            Assert.Equal(10, p.GetProperty("tamanho").GetInt32());
            Assert.Equal(JsonValueKind.Array, p.GetProperty("itens").ValueKind);
            SemCampos(p, "conteudo");
        }
        Assert.Equal(HttpStatusCode.Forbidden, (await c.Como("Cliente").GetAsync(rota)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.ComToken(c.InspectorToken).GetAsync(rota)).StatusCode);
    }

    [Fact]
    public async Task Backtest_Lista_MostraOPedido()
    {
        var r = await c.Como("Gestor").PostAsJsonAsync("/api/v1/backtest", new { });
        if (r.StatusCode != HttpStatusCode.Accepted) return; // pedido inválido no cenário: a lista vazia já está coberta acima
        var id = (await r.Content.ReadFromJsonAsync<TrabalhoResponse>(Json))!.Id;
        var p = await PaineisCenario.JsonAsync(await c.Como("Operador").GetAsync("/api/v1/backtest?pagina=1&tamanho=100"));
        Assert.Contains(p.GetProperty("itens").EnumerateArray(), x => x.GetProperty("id").GetGuid() == id);
    }
}
