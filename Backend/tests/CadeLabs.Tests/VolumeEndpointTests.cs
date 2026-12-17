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
        builder.UseSetting("Importacao:EmMassaActiva", "true");
    }
}

public class VolumeEndpointTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private readonly ApiFactory _factory = new() { ImportacaoEmMassa = true };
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

    private async Task<HttpResponseMessage> EnviarMassaAsync(byte[] conteudo, string nome = "dados.csv", string query = "", HttpClient? http = null)
    {
        var form = new MultipartFormDataContent { { new ByteArrayContent(conteudo), "ficheiro", nome } };
        return await (http ?? _http).PostAsync($"/api/v1/observacoes/importar-massa{query}", form);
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
            () => EnviarMassaAsync(Encoding.UTF8.GetBytes(CsvCanonico("E1", 2)), http: http),
            () => http.PostAsync("/api/v1/observacoes/importar", new StringContent(CsvCanonico("E1", 2), Encoding.UTF8, "text/csv")),
            () => http.PostAsync($"/api/v1/lotes?fonteId={Guid.NewGuid()}", new StringContent("a,b\n1,2\n", Encoding.UTF8, "text/csv")),
            () => http.PostAsync("/api/v1/camadas?nome=x", new StringContent("{}", Encoding.UTF8, "application/json")),
            () => http.GetAsync("/api/v1/observacoes/exportar?inicio=2025-01-01&fim=2025-12-31"),
            () => http.PutAsync("/api/v1/ficheiros/abc/uso?usoPermitido=Livre&motivo=x", null)
        };
        foreach (var pedido in pedidos)
        {
            var r = await pedido();
            Assert.Equal(HttpStatusCode.Forbidden, r.StatusCode);
            Assert.Equal("SEM_PERMISSAO", await CodigoAsync(r));
        }
    }

    [Fact]
    public async Task ImportacaoEmMassa_Devolve202ComTrabalho_RetryAfter_ECorreForaDoPedido()
    {
        var r = await EnviarMassaAsync(Encoding.UTF8.GetBytes(CsvCanonico("MASSA-1", 40)), "../../etc/estacao.csv");
        Assert.Equal(HttpStatusCode.Accepted, r.StatusCode);
        var corpo = (await r.Content.ReadFromJsonAsync<ImportacaoRecebidaResponse>(Json))!;
        Assert.Equal("estacao.csv", corpo.Nome);                                   // nome saneado, nunca caminho
        Assert.Equal(UsoPermitido.Restrito, corpo.UsoPermitido);                   // por defeito, não sai em exportações
        Assert.Equal(EstadoTrabalho.Pendente, corpo.Trabalho.Estado);
        Assert.Equal($"/api/v1/trabalhos/{corpo.Trabalho.Id}", r.Headers.Location!.ToString());
        Assert.Equal(0, await NaBaseAsync(db => db.ObservacoesPrecipitacao.CountAsync())); // o pedido não importou nada

        var estado = await _http.GetAsync(corpo.Trabalho.Id is var id ? $"/api/v1/trabalhos/{id}" : "");
        Assert.NotNull(estado.Headers.RetryAfter);

        Assert.True(await CorrerFilaAsync() >= 3);                                 // importar → pêntadas → climatologia
        var fim = (await _http.GetFromJsonAsync<TrabalhoResponse>($"/api/v1/trabalhos/{corpo.Trabalho.Id}", Json))!;
        Assert.Equal((EstadoTrabalho.Concluido, 100), (fim.Estado, fim.Progresso));
        Assert.Null(fim.RetryAfterSegundos);
        Assert.Equal(40, await NaBaseAsync(db => db.ObservacoesPrecipitacao.CountAsync()));
        Assert.True(await NaBaseAsync(db => db.AcumuladosPentada.CountAsync()) > 0);
        Assert.Equal(72, await NaBaseAsync(db => db.ClimatologiasPentada.CountAsync()));

        // Auditoria do upload: quem, hash e resultado.
        var auditoria = await NaBaseAsync(db => db.RegistosAuditoria.Where(a => a.Accao == "ReceberFicheiro").Select(a => a.Detalhe).ToListAsync());
        Assert.Contains(auditoria, d => d.Contains(corpo.Hash) && d.Contains("quarentena"));

        // O mesmo ficheiro outra vez: mesmo trabalho (idempotência), nada duplicado.
        var r2 = await EnviarMassaAsync(Encoding.UTF8.GetBytes(CsvCanonico("MASSA-1", 40)));
        var corpo2 = (await r2.Content.ReadFromJsonAsync<ImportacaoRecebidaResponse>(Json))!;
        Assert.False(corpo2.FicheiroNovo);
        Assert.Equal(corpo.Trabalho.Id, corpo2.Trabalho.Id);
        await CorrerFilaAsync();
        Assert.Equal(40, await NaBaseAsync(db => db.ObservacoesPrecipitacao.CountAsync()));
    }

    [Fact]
    public async Task WorkerReiniciadoDepoisDeGravarMasAntesDeFechar_RetomaSemDuplicar()
    {
        var r = await EnviarMassaAsync(Encoding.UTF8.GetBytes(CsvCanonico("RETOMA-1", 30)));
        var id = (await r.Content.ReadFromJsonAsync<ImportacaoRecebidaResponse>(Json))!.Trabalho.Id;
        var motor = _factory.Services.GetRequiredService<MotorTrabalhos>();
        Assert.Equal([id], await motor.ReclamarAsync(1, default));
        await motor.ExecutarAsync(id, default);
        Assert.Equal(30, await NaBaseAsync(db => db.ObservacoesPrecipitacao.CountAsync()));

        // O processo morre depois do commit e antes de marcar Concluido: o trabalho fica EmCurso com a posse a expirar.
        await NaBaseAsync(async db =>
        {
            var t = await db.Trabalhos.SingleAsync(x => x.Id == id);
            (t.Estado, t.Worker, t.BloqueadoAte, t.TerminadoEm) = (EstadoTrabalho.EmCurso, "processo-morto", DateTime.UtcNow.AddMinutes(-1), null);
            return await db.SaveChangesAsync();
        });

        Assert.Contains(id, await motor.ReclamarAsync(10, default));
        await motor.ExecutarAsync(id, default);
        var t = await NaBaseAsync(db => db.Trabalhos.AsNoTracking().SingleAsync(x => x.Id == id));
        Assert.Equal((EstadoTrabalho.Concluido, 2), (t.Estado, t.Tentativas));
        Assert.Equal(30, await NaBaseAsync(db => db.ObservacoesPrecipitacao.CountAsync()));
    }

    [Fact]
    public async Task ZipBomba_PathTraversal_Xlsx_EBinario_SaoRecusadosEAuditados()
    {
        var bomba = await EnviarMassaAsync(ZipsTeste.Bomba(), "dados.zip");
        Assert.Equal(HttpStatusCode.BadRequest, bomba.StatusCode);
        Assert.Equal("ZIP_BOMBA", await CodigoAsync(bomba));

        var traversal = await EnviarMassaAsync(ZipsTeste.Zip(("../../../tmp/x.csv", Encoding.UTF8.GetBytes(CsvCanonico("T", 2)))), "ok.zip");
        Assert.Equal("ZIP_CAMINHO_INVALIDO", await CodigoAsync(traversal));

        var xlsx = await EnviarMassaAsync(ZipsTeste.Xlsx(), "dados.csv");                  // a extensão mente; o conteúdo não
        Assert.Equal("XLSX_PELO_EXTRACTOR", await CodigoAsync(xlsx));

        var png = await _http.PostAsync("/api/v1/observacoes/importar",
            new ByteArrayContent([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13]) { Headers = { ContentType = new MediaTypeHeaderValue("text/csv") } });
        Assert.Equal("TIPO_NAO_ACEITE", await CodigoAsync(png));

        Assert.Equal(0, await NaBaseAsync(db => db.FicheirosRecebidos.CountAsync()));     // nada guardado
        var recusas = await NaBaseAsync(db => db.RegistosAuditoria.Where(a => a.Accao == "ReceberFicheiro").Select(a => a.Detalhe).ToListAsync());
        Assert.Contains(recusas, d => d.Contains("ZIP_BOMBA"));
        Assert.Contains(recusas, d => d.Contains("ZIP_CAMINHO_INVALIDO"));
    }

    [Fact]
    public async Task ZipDeCsvCanonicos_ImportaCadaFicheiro_EUmFicheiroComErroNaoBloqueiaOsOutros()
    {
        var zip = ZipsTeste.Zip(("lote/a.csv", Encoding.UTF8.GetBytes(CsvCanonico("ZIP-A", 10))),
            ("lote/b.csv", Encoding.UTF8.GetBytes(CsvCanonico("ZIP-B", 10, mm: _ => "-5"))));
        var r = await EnviarMassaAsync(zip, "lote.zip");
        var id = (await r.Content.ReadFromJsonAsync<ImportacaoRecebidaResponse>(Json))!.Trabalho.Id;
        await CorrerFilaAsync();
        var t = (await _http.GetFromJsonAsync<TrabalhoResponse>($"/api/v1/trabalhos/{id}", Json))!;
        Assert.Equal(EstadoTrabalho.Concluido, t.Estado);
        Assert.Contains(t.Mensagens, m => m.Contains("b.csv") && m.Contains("ESQUEMA_INVALIDO"));
        Assert.Equal(10, await NaBaseAsync(db => db.ObservacoesPrecipitacao.CountAsync()));
    }

    [Fact]
    public async Task Exportacao_NeutralizaFormulas_ENaoIncluiFicheirosRestritos()
    {
        await EnviarMassaAsync(Encoding.UTF8.GetBytes(CsvCanonico("=1+2*cmd", 3, lat: -12.5, lon: 15.5)), "livre.csv", "?usoPermitido=Livre");
        await EnviarMassaAsync(Encoding.UTF8.GetBytes(CsvCanonico("RESTRITA-1", 3, lat: -11.5, lon: 15.0)), "restrito.csv");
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

        // Libertar o ficheiro restrito (auditado, com motivo) passa a incluí-lo.
        var hash = await NaBaseAsync(db => db.FicheirosRecebidos.Where(f => f.Nome == "restrito.csv").Select(f => f.Hash).SingleAsync());
        Assert.Equal(HttpStatusCode.OK, (await _http.PutAsync($"/api/v1/ficheiros/{hash}/uso?usoPermitido=Livre&motivo=Licença%20CC-BY", null)).StatusCode);
        var r2 = await _http.GetAsync("/api/v1/observacoes/exportar?inicio=2025-11-01&fim=2025-11-30");
        Assert.Equal(7, (await r2.Content.ReadAsStringAsync()).Split("\r\n", StringSplitOptions.RemoveEmptyEntries).Length);
    }

    [Fact]
    public async Task JanelaEMapa_ComCompletude_EMapaComETagQueMudaQuandoChegamDados()
    {
        await EnviarMassaAsync(Encoding.UTF8.GetBytes(CsvCanonico("JANELA-1", 30)));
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

        await EnviarMassaAsync(Encoding.UTF8.GetBytes(CsvCanonico("JANELA-2", 30, lat: -12.0, lon: 16.0)));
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
            ultimo = await http.PostAsync("/api/v1/observacoes/importar", new StringContent(CsvCanonico($"RL-{i}", 1), Encoding.UTF8, "text/csv"));
        Assert.Equal(HttpStatusCode.TooManyRequests, ultimo!.StatusCode);
        Assert.Equal("LIMITE_PEDIDOS", await CodigoAsync(ultimo));
        Assert.NotNull(ultimo.Headers.RetryAfter);
    }
}
