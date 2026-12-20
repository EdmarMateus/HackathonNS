using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Trabalhos;
using CadeLabs.Domain.Enums;
using CadeLabs.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CadeLabs.Tests;

public class ApiFactoryLimiteUploads : ApiFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("Uploads:PedidosPorMinuto", "2");
    }
}

public class VolumeEndpointTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private readonly ApiFactory _factory = new();
    private HttpClient _http = null!;

    public async Task InitializeAsync()
    {
        await _factory.SemearAsync();
        _http = _factory.CreateClientFuncionario();
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    private static string CsvCanonico(string local, int dias, string versao = "v3-prelim", double lat = -14.9177, double lon = 13.4925,
        Func<int, string>? mm = null) =>
        string.Join("\n", new[] { ContratoV1Teste.Cabecalho }.Concat(Enumerable.Range(0, dias).Select(i =>
        {
            var d = new DateOnly(2025, 11, 1).AddDays(i).ToString("yyyy-MM-dd");
            return ContratoV1Teste.Linha("CHIRPS", local, d, d, mm?.Invoke(i) ?? (i % 7 == 3 ? "" : $"{i % 5}.5"), versao, lat: lat, lon: lon);
        }))) + "\n";

    private async Task ImportarAsync(string csv, string nome = "dados.csv", UsoPermitido uso = UsoPermitido.Livre)
    {
        var r = await _factory.IngerirAsync(csv, nome);
        await NaBaseAsync(async db =>
        {
            (await db.FicheirosRecebidos.SingleAsync(f => f.Hash == r.HashOrigem)).UsoPermitido = uso;
            return await db.SaveChangesAsync();
        });
        await _http.PostAsync("/api/v1/trabalhos/recalcular-pentadas", null);
    }

    private async Task<int> CorrerFilaAsync()
    {
        var motor = _factory.Services.GetRequiredService<MotorTrabalhos>();
        var total = 0;
        for (var i = 0; i < 20; i++)
        {
            var ids = await motor.ReclamarAsync(10, default);
            if (ids.Count == 0) break;
            foreach (var id in ids) await motor.ExecutarAsync(id, default);
            total += ids.Count;
        }
        return total;
    }

    private async Task<T> NaBaseAsync<T>(Func<AppDbContext, Task<T>> f)
    {
        using var s = _factory.Services.CreateScope();
        return await f(s.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    private static async Task<string?> CodigoAsync(HttpResponseMessage r) =>
        JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement.TryGetProperty("codigo", out var c) ? c.GetString() : null;

    [Theory]
    [InlineData("Agricultor")]
    [InlineData("Inspector")]
    public async Task PoliticaPodeCarregarDados_RecusaAgricultorEInspector(string perfil)
    {
        var http = _factory.CreateClient();
        http.DefaultRequestHeaders.Add("X-Demo-Perfil", perfil);
        var pedidos = new Func<Task<HttpResponseMessage>>[]
        {
            () => http.PostAsync($"/api/v1/fontes/{Guid.NewGuid()}/ingerir", null),
            () => http.PostAsync("/api/v1/trabalhos/recalcular-pentadas", null),
            () => http.PostAsync("/api/v1/camadas?nome=x", new StringContent("{}", Encoding.UTF8, "application/json")),
            () => http.GetAsync("/api/v1/observacoes/exportar?inicio=2025-01-01&fim=2025-12-31")
        };
        foreach (var pedido in pedidos)
        {
            var r = await pedido();
            Assert.Equal(HttpStatusCode.Forbidden, r.StatusCode);
            Assert.Equal("SEM_PERMISSAO", await CodigoAsync(r));
        }
    }

    [Fact]
    public async Task RecalcularPentadas_Devolve202ComRetryAfter_ECorreForaDoPedido()
    {
        await _factory.IngerirAsync(CsvCanonico("MASSA-1", 40));
        var r = await _http.PostAsync("/api/v1/trabalhos/recalcular-pentadas", null);
        Assert.Equal(HttpStatusCode.Accepted, r.StatusCode);
        var trabalho = (await r.Content.ReadFromJsonAsync<TrabalhoResponse>(Json))!;
        Assert.Equal(EstadoTrabalho.Pendente, trabalho.Estado);
        Assert.Equal($"/api/v1/trabalhos/{trabalho.Id}", r.Headers.Location!.ToString());
        Assert.Equal(0, await NaBaseAsync(db => db.AcumuladosPentada.CountAsync())); // o pedido não calculou nada
        Assert.NotNull((await _http.GetAsync($"/api/v1/trabalhos/{trabalho.Id}")).Headers.RetryAfter);

        Assert.True(await CorrerFilaAsync() >= 2);                                 // pêntadas → climatologia
        var fim = (await _http.GetFromJsonAsync<TrabalhoResponse>($"/api/v1/trabalhos/{trabalho.Id}", Json))!;
        Assert.Equal((EstadoTrabalho.Concluido, 100), (fim.Estado, fim.Progresso));
        Assert.Null(fim.RetryAfterSegundos);
        Assert.True(await NaBaseAsync(db => db.AcumuladosPentada.CountAsync()) > 0);
        Assert.Equal(72, await NaBaseAsync(db => db.ClimatologiasPentada.CountAsync()));
    }

    [Fact]
    public async Task Camadas_RecusamXlsxEBinario_PeloConteudo()
    {
        foreach (var (bytes, codigo) in new[] { (ZipsTeste.Xlsx(), "XLSX_NAO_ACEITE"), (new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13 }, "TIPO_NAO_ACEITE") })
        {
            var form = new MultipartFormDataContent { { new ByteArrayContent(bytes), "ficheiro", "limites.geojson" } }; // a extensão mente; o conteúdo não
            Assert.Equal(codigo, await CodigoAsync(await _http.PostAsync("/api/v1/camadas?nome=Limites", form)));
        }
    }

    [Fact]
    public async Task Exportacao_NeutralizaFormulas_ENaoIncluiFicheirosRestritos()
    {
        await ImportarAsync(CsvCanonico("=1+2*cmd", 3, lat: -12.5, lon: 15.5), "livre.csv");
        await ImportarAsync(CsvCanonico("RESTRITA-1", 3, lat: -11.5, lon: 15.0), "restrito.csv", UsoPermitido.Restrito);
        await CorrerFilaAsync();

        var r = await _http.GetAsync("/api/v1/observacoes/exportar?inicio=2025-11-01&fim=2025-11-30");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal("3", r.Headers.GetValues("X-Observacoes-Restritas-Excluidas").Single());
        var linhas = (await r.Content.ReadAsStringAsync()).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(4, linhas.Length);                                      // cabeçalho + 3 (as restritas ficam de fora)
        Assert.All(linhas.Skip(1), l => Assert.StartsWith("CHIRPS,v3-prelim,'=1+2*cmd,Estacao,", l));
        Assert.DoesNotContain(linhas, l => l.Contains("RESTRITA-1"));
        var auditoria = await NaBaseAsync(db => db.RegistosAuditoria.Where(a => a.Accao == "ExportarObservacoes").CountAsync());
        Assert.Equal(1, auditoria);
    }

    [Fact]
    public async Task JanelaEMapa_ComCompletude_EMapaComETagQueMudaQuandoChegamDados()
    {
        await ImportarAsync(CsvCanonico("JANELA-1", 30));
        await CorrerFilaAsync();
        var localId = await NaBaseAsync(db => db.LocaisObservacao.Where(l => l.Codigo == "JANELA-1").Select(l => l.Id).SingleAsync());
        var fonteId = await NaBaseAsync(db => db.FontesDados.Where(f => f.Codigo == "CHIRPS").Select(f => f.Id).SingleAsync());

        var a = (await _http.GetFromJsonAsync<AcumuladoJanelaResponse>($"/api/v1/locais-observacao/{localId}/acumulado?inicio=2025-11-01&fim=2025-11-30", Json))!;
        var esperado = Enumerable.Range(0, 30).Where(i => i % 7 != 3).Sum(i => i % 5 + 0.5m);
        Assert.Equal((esperado, 26, 30, false), (a.Milimetros!.Value, a.DiasComDado, a.DiasEsperados, a.Completo));

        var url = $"/api/v1/mapa/locais?fonteId={fonteId}&inicio=2025-11-01&fim=2025-11-30";
        var m1 = await _http.GetAsync(url);
        var etag = m1.Headers.ETag!;
        var pedido = new HttpRequestMessage(HttpMethod.Get, url) { Headers = { IfNoneMatch = { etag } } };
        Assert.Equal(HttpStatusCode.NotModified, (await _http.SendAsync(pedido)).StatusCode);

        await ImportarAsync(CsvCanonico("JANELA-2", 30, lat: -12.0, lon: 16.0));
        await CorrerFilaAsync();
        var m2 = await _http.GetAsync(url);
        Assert.NotEqual(etag, m2.Headers.ETag);
        Assert.Equal(2, (await m2.Content.ReadFromJsonAsync<MapaResponse>(Json))!.Pontos.Count);
    }

    [Fact]
    public async Task Catalogos_TemETag_E304()
    {
        var r = await _http.GetAsync("/api/v1/catalogos/provincias");
        Assert.NotNull(r.Headers.ETag);
        var p = new HttpRequestMessage(HttpMethod.Get, "/api/v1/catalogos/provincias") { Headers = { IfNoneMatch = { r.Headers.ETag! } } };
        Assert.Equal(HttpStatusCode.NotModified, (await _http.SendAsync(p)).StatusCode);
    }

    [Fact]
    public async Task Trabalhos_PaginacaoPorCursor_ECancelarPendenteAudita()
    {
        for (var i = 0; i < 3; i++)
            Assert.Equal(HttpStatusCode.Accepted, (await _http.PostAsync($"/api/v1/trabalhos/recalcular-pentadas?localId={Guid.NewGuid()}", null)).StatusCode);
        var p1 = (await _http.GetFromJsonAsync<PaginaResponse<TrabalhoResponse>>("/api/v1/trabalhos?limite=2", Json))!;
        Assert.Equal(2, p1.Itens.Count);
        Assert.NotNull(p1.Cursor);
        var p2 = (await _http.GetFromJsonAsync<PaginaResponse<TrabalhoResponse>>($"/api/v1/trabalhos?limite=2&cursor={p1.Cursor}", Json))!;
        Assert.Single(p2.Itens);
        Assert.Null(p2.Cursor);
        Assert.Empty(p1.Itens.Select(t => t.Id).Intersect(p2.Itens.Select(t => t.Id)));

        var c = await _http.PostAsync($"/api/v1/trabalhos/{p2.Itens[0].Id}/cancelar?motivo=teste", null);
        Assert.Equal(EstadoTrabalho.Cancelado, (await c.Content.ReadFromJsonAsync<TrabalhoResponse>(Json))!.Estado);
        Assert.Equal("TRABALHO_TERMINADO", await CodigoAsync(await _http.PostAsync($"/api/v1/trabalhos/{p2.Itens[0].Id}/cancelar", null)));
        Assert.Equal(1, await NaBaseAsync(db => db.RegistosAuditoria.CountAsync(a => a.Accao == "CancelarTrabalho")));
    }

    [Fact]
    public async Task Saude_ProntoComBaseEWorker_ECorrelationIdDevolvido()
    {
        var pedido = new HttpRequestMessage(HttpMethod.Get, "/health/ready") { Headers = { { "X-Correlation-Id", "pedido-123" } } };
        var r = await _http.SendAsync(pedido);
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal("pedido-123", r.Headers.GetValues("X-Correlation-Id").Single());
        var corpo = JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal("ok", corpo.GetProperty("baseDados").GetString());
        Assert.Equal("desligado", corpo.GetProperty("worker").GetProperty("estado").GetString());

        var mau = new HttpRequestMessage(HttpMethod.Get, "/health") { Headers = { { "X-Correlation-Id", "a\"b<script>" } } };
        Assert.NotEqual("a\"b<script>", (await _http.SendAsync(mau)).Headers.GetValues("X-Correlation-Id").Single());
    }

    [Fact]
    public async Task RespostasJsonGrandes_VemComprimidas()
    {
        var pedido = new HttpRequestMessage(HttpMethod.Get, "/api/v1/catalogos/provincias") { Headers = { { "Accept-Encoding", "br, gzip" } } };
        var r = await _factory.CreateDefaultClient().SendAsync(pedido);
        Assert.Contains(r.Content.Headers.ContentEncoding, e => e is "br" or "gzip");
    }

    [Fact]
    public async Task LimitacaoDePedidos_NosUploads_Devolve429ComRetryAfter()
    {
        await using var f = new ApiFactoryLimiteUploads();
        await f.SemearAsync();
        var http = f.CreateClientFuncionario();
        HttpResponseMessage? ultimo = null;
        for (var i = 0; i < 3; i++)
            ultimo = await http.PostAsync("/api/v1/camadas?nome=x", new StringContent("{}", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.TooManyRequests, ultimo!.StatusCode);
        Assert.Equal("LIMITE_PEDIDOS", await CodigoAsync(ultimo));
        Assert.NotNull(ultimo.Headers.RetryAfter);
    }
}
