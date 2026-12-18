using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Domain.Enums;
using CadeLabs.Infrastructure.Persistence;
using CadeLabs.Infrastructure.Persistence.Seed;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CadeLabs.Tests;

/// <summary>API completa (pipeline, middleware de erros, seed) sobre uma BD em memória. Nunca toca no PostgreSQL.</summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _bd = $"testes-{Guid.NewGuid()}";

    /// <summary>Liga a entrada em massa (Importacao:EmMassaActiva), desligada por omissão desde a importação por ficheiro (F1).</summary>
    public bool ImportacaoEmMassa { get; init; }

    /// <summary>
    /// Sem prazo de pedido nos testes: com a suite inteira em paralelo numa máquina carregada, os 100 s por omissão do HttpClient
    /// davam falhas intermitentes que nada tinham a ver com o que se verifica. Os limites da API em produção não mudam.
    /// </summary>
    protected override void ConfigureClient(HttpClient client)
    {
        base.ConfigureClient(client);
        client.Timeout = Timeout.InfiniteTimeSpan;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        if (ImportacaoEmMassa) builder.UseSetting("Importacao:EmMassaActiva", "true");
        builder.UseSetting("ConnectionStrings:Default", "Host=nao-usado;Database=nao-usado");
        builder.UseSetting("Database:ApplyMigrationsOnStartup", "false");
        builder.UseSetting("Database:ArranqueEmSegundoPlano", "false"); // base pronta antes do 1.º pedido, em qualquer ambiente
        builder.UseSetting("Trabalhos:WorkerActivo", "false");     // os testes do motor conduzem-no à mão
        builder.UseSetting("Uploads:PedidosPorMinuto", "100000");  // a limitação de pedidos tem teste próprio
        builder.UseSetting("Logging:Formato", "simples");
        builder.UseSetting("Autenticacao:IteracoesPbkdf2", "1000");   // 600 000 em produção
        builder.UseSetting("Autenticacao:Demo:Activo", "true");       // emissor local e utilizadores de demonstração
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<DbContextOptions>();
            services.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(_bd)
                .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)));
        });
    }

    /// <summary>Cliente com o perfil que satisfaz a política PodeCarregarDados (uploads e importações).</summary>
    public HttpClient CreateClientFuncionario()
    {
        var http = CreateClient();
        http.DefaultRequestHeaders.Add("X-Demo-Perfil", "FuncionarioNossa");
        return http;
    }

    public async Task SemearAsync()
    {
        using var scope = Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<DadosReferenciaSeeder>().SeedAsync();
    }
}

public class ObservacoesEndpointTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private static readonly string Csv = Encoding.UTF8.GetString(ContratoV1Teste.Csv(
        ContratoV1Teste.Linha("CHIRPS", "INAMET-LUBANGO", "2026-11-01", "2026-11-01", "12.5", "v3-prelim"),
        ContratoV1Teste.Linha("CHIRPS", "INAMET-LUBANGO", "2026-11-02", "2026-11-02", "", "v3-prelim"),
        ContratoV1Teste.Linha("CHIRPS", "INAMET-LUBANGO", "2026-11-03", "2026-11-03", "0", "v3-prelim")));

    private readonly ApiFactory _factory = new();
    private HttpClient _http = null!;

    public async Task InitializeAsync()
    {
        await _factory.SemearAsync();
        _http = _factory.CreateClientFuncionario();
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    private Task<HttpResponseMessage> ImportarAsync(string csv) =>
        _http.PostAsync("/api/v1/observacoes/importar", new StringContent(csv, Encoding.UTF8, "text/csv"));

    private async Task<Guid> LocalIdAsync(string codigo)
    {
        using var scope = _factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<AppDbContext>().LocaisObservacao.Where(l => l.Codigo == codigo).Select(l => l.Id).SingleAsync();
    }

    [Fact]
    public async Task ImportarDuasVezes_NaoDuplica_ECelulaVaziaVoltaComoNulo()
    {
        var r1 = await ImportarAsync(Csv);
        var r2 = await ImportarAsync(Csv);

        Assert.Equal(HttpStatusCode.OK, r1.StatusCode);
        Assert.Equal(HttpStatusCode.OK, r2.StatusCode);
        var i1 = (await r1.Content.ReadFromJsonAsync<IngestaoObservacoesResponse>(Json))!;
        var i2 = (await r2.Content.ReadFromJsonAsync<IngestaoObservacoesResponse>(Json))!;
        Assert.Equal((3, 1), (i1.Gravadas, i1.EmFalta));
        Assert.Equal((0, 3, false), (i2.Gravadas, i2.JaExistentes, i2.FicheiroNovo));

        var local = await LocalIdAsync("INAMET-LUBANGO");
        var get = await _http.GetAsync($"/api/v1/observacoes?localId={local}&inicio=2026-11-01&fim=2026-11-30");
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
        using var doc = JsonDocument.Parse(await get.Content.ReadAsStringAsync());
        var lista = doc.RootElement.EnumerateArray().ToList();
        Assert.Equal(3, lista.Count);
        var vazia = lista.Single(o => o.GetProperty("inicio").GetString() == "2026-11-02");
        Assert.Equal(JsonValueKind.Null, vazia.GetProperty("milimetros").ValueKind);
        Assert.Equal("EmFalta", vazia.GetProperty("qualidade").GetString());
        Assert.Equal(0m, lista.Single(o => o.GetProperty("inicio").GetString() == "2026-11-03").GetProperty("milimetros").GetDecimal());
    }

    [Fact]
    public async Task ImportarPorMultipart_Funciona()
    {
        using var form = new MultipartFormDataContent();
        var ficheiro = new ByteArrayContent(Encoding.UTF8.GetBytes(Csv));
        ficheiro.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
        form.Add(ficheiro, "ficheiro", "chirps-nov.csv");

        var r = await _http.PostAsync("/api/v1/observacoes/importar", form);

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal(3, (await r.Content.ReadFromJsonAsync<IngestaoObservacoesResponse>(Json))!.Gravadas);
    }

    [Fact]
    public async Task CsvInvalido_Devolve400ProblemDetailsComCodigoEErrosPorLinha()
    {
        var r = await ImportarAsync(Encoding.UTF8.GetString(ContratoV1Teste.Csv(
            ContratoV1Teste.Linha("NAO-EXISTE", "INAMET-LUBANGO", "2026-11-01", "2026-11-01", "1", "v1"))));

        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Equal("application/problem+json", r.Content.Headers.ContentType?.MediaType);
        using var doc = JsonDocument.Parse(await r.Content.ReadAsStringAsync());
        Assert.Equal("IMPORTACAO_INVALIDA", doc.RootElement.GetProperty("codigo").GetString());
        var erro = doc.RootElement.GetProperty("errors").GetProperty("linha 2: fonte")[0].GetString();
        Assert.StartsWith("FONTE_DESCONHECIDA", erro);
    }

    [Fact]
    public async Task ListarSemParametros_Devolve400ComCodigo()
    {
        var r = await _http.GetAsync("/api/v1/observacoes");
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        using var doc = JsonDocument.Parse(await r.Content.ReadAsStringAsync());
        Assert.Equal("PARAMETROS_EM_FALTA", doc.RootElement.GetProperty("codigo").GetString());
        Assert.True(doc.RootElement.GetProperty("errors").TryGetProperty("localId", out _));
    }

    [Fact]
    public async Task ActivarOInamet_PassaOPrincipalDoChirpsParaOInamet()
    {
        var fontes = (await _http.GetFromJsonAsync<List<FonteResponse>>("/api/v1/fontes", Json))!;
        Assert.Equal(11, fontes.Count); // 10 do FontesObservacoesSeed (fecho dos dados: + GGPEN, ERA5, NASA_POWER, CHIRPS_PENTADAS) + NOSSA_ESTACOES
        var inamet = fontes.Single(f => f.Codigo == FontesObservacoesSeed.Inamet);
        Assert.False(inamet.Activa);

        async Task<string> PrincipalNaHuila() =>
            (await _http.GetFromJsonAsync<List<AtribuicaoFonteResponse>>("/api/v1/atribuicoes?provincia=Huila", Json))!
            .Single(a => a.Papel == PapelFonte.Principal && a.Efectiva).FonteCodigo;

        Assert.Equal(FontesObservacoesSeed.Chirps, await PrincipalNaHuila());

        var put = await _http.PutAsJsonAsync($"/api/v1/fontes/{inamet.Id}/estado",
            new { activa = true, motivo = "Séries INAMET recebidas." });
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);

        Assert.Equal(FontesObservacoesSeed.Inamet, await PrincipalNaHuila());
    }

    [Fact]
    public async Task ImportarJson_DoContratoV1_Funciona()
    {
        static object Obs(string codigo, string tipo, double lat, double lon, int dia, decimal? mm) => new
        {
            fonte = "CHIRPS", versaoConjunto = "v3-final",
            local = new { tipo, codigo, latitude = lat, longitude = lon, altitude = (double?)null },
            inicio = $"2026-11-{dia:00}T00:00:00Z", fim = $"2026-11-{dia + 1:00}T00:00:00Z", granularidade = "Diaria",
            milimetros = mm, qualidade = mm is null ? "EmFalta" : "Actualizado", hashBruto = ContratoV1Teste.Hash
        };
        var envelope = new
        {
            contrato = "observacao_v1",
            observacoes = new[]
            {
                Obs("INAMET-LUBANGO", "Estacao", -14.9177, 13.4925, 1, 12.5m),
                Obs("INAMET-LUBANGO", "Estacao", -14.9177, 13.4925, 2, null),
                Obs("CELULA-TESTE", "Celula", -14.925, 13.475, 1, 0m)
            }
        };
        var r = await _http.PostAsync("/api/v1/observacoes/importar",
            new StringContent(JsonSerializer.Serialize(envelope), Encoding.UTF8, "application/json"));

        var corpo = await r.Content.ReadAsStringAsync();
        Assert.True(r.StatusCode == HttpStatusCode.OK, corpo);
        var i = JsonSerializer.Deserialize<IngestaoObservacoesResponse>(corpo, Json)!;
        Assert.Equal((3, 1, 1, "observacao_v1"), (i.Gravadas, i.EmFalta, i.LocaisCriados, i.Contrato)); // CELULA-TESTE é nova
    }

    [Fact]
    public async Task EsquemaDoContrato_EServidoTalComoEstaEmDocs()
    {
        var r = await _http.GetAsync("/api/v1/contratos/observacao_v1");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        using var doc = JsonDocument.Parse(await r.Content.ReadAsStringAsync());
        Assert.Equal("observacao_v1", doc.RootElement.GetProperty("title").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, (await _http.GetAsync("/api/v1/contratos/observacao_v9")).StatusCode);
    }

    [Fact]
    public async Task IngerirFonteSimulada_PeloAdaptadorDaConfiguracao()
    {
        var fontes = (await _http.GetFromJsonAsync<List<FonteResponse>>("/api/v1/fontes", Json))!;
        var simulada = fontes.Single(f => f.Codigo == FontesObservacoesSeed.Simulada);
        Assert.Equal("FonteSimulada", simulada.TipoAdapter);
        // Fecho dos dados: o ERA5 tem adaptador HTTP próprio (Era5OpenMeteo); as outras entram por ficheiro.
        Assert.Equal("Era5OpenMeteo", fontes.Single(f => f.Codigo == FontesObservacoesSeed.Era5).TipoAdapter);
        Assert.All(fontes.Where(f => f.Codigo is not (FontesObservacoesSeed.Simulada or FontesObservacoesSeed.Era5)),
            f => Assert.Equal("ImportadorFicheiro", f.TipoAdapter));
        var local = await LocalIdAsync("INAMET-LUBANGO");

        var r = await _http.PostAsync($"/api/v1/fontes/{simulada.Id}/ingerir?localId={local}&inicio=2026-11-01&fim=2026-11-30", null);
        var corpo = await r.Content.ReadAsStringAsync();
        Assert.True(r.StatusCode == HttpStatusCode.OK, corpo);
        Assert.Equal(30, JsonSerializer.Deserialize<IngestaoObservacoesResponse>(corpo, Json)!.Gravadas);

        var repetir = await _http.PostAsync($"/api/v1/fontes/{simulada.Id}/ingerir?localId={local}&inicio=2026-11-01&fim=2026-11-30", null);
        Assert.Equal(0, (await repetir.Content.ReadFromJsonAsync<IngestaoObservacoesResponse>(Json))!.Gravadas);
    }

    [Fact]
    public async Task MudarPapelPorPut_ExigeMotivoEFicaNaAuditoria()
    {
        var huila = (await _http.GetFromJsonAsync<List<AtribuicaoFonteResponse>>("/api/v1/atribuicoes?provincia=Huila", Json))!;
        var chirps = huila.Single(a => a.FonteCodigo == FontesObservacoesSeed.Chirps && a.Papel == PapelFonte.Principal);

        var semMotivo = await _http.PutAsJsonAsync($"/api/v1/atribuicoes/{chirps.Id}/papel", new { papel = "Sombra" });
        Assert.Equal(HttpStatusCode.BadRequest, semMotivo.StatusCode);
        using (var doc = JsonDocument.Parse(await semMotivo.Content.ReadAsStringAsync()))
            Assert.Equal("MOTIVO_OBRIGATORIO", doc.RootElement.GetProperty("codigo").GetString());

        var put = await _http.PutAsJsonAsync($"/api/v1/atribuicoes/{chirps.Id}/papel", new { papel = "Sombra", motivo = "Teste de sombra." });
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        Assert.Equal(PapelFonte.Sombra, (await put.Content.ReadFromJsonAsync<AtribuicaoFonteResponse>(Json))!.Papel);

        using var scope = _factory.Services.CreateScope();
        var bd = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var registo = await bd.RegistosAuditoria.SingleAsync(r => r.EntidadeId == chirps.Id);
        Assert.Contains("Antes: CHIRPS em Huíla", registo.Detalhe);
        Assert.Contains("Motivo: Teste de sombra.", registo.Detalhe);
    }

    [Fact]
    public async Task Comparacao_SemParametros400_ComParametros200()
    {
        var fontes = (await _http.GetFromJsonAsync<List<FonteResponse>>("/api/v1/fontes", Json))!;
        var chirps = fontes.Single(f => f.Codigo == FontesObservacoesSeed.Chirps);
        var era5 = fontes.Single(f => f.Codigo == FontesObservacoesSeed.Era5Land);

        Assert.Equal(HttpStatusCode.BadRequest, (await _http.GetAsync($"/api/v1/fontes/{chirps.Id}/comparacao")).StatusCode);
        var r = await _http.GetAsync($"/api/v1/fontes/{chirps.Id}/comparacao?contra={era5.Id}&regiao=CentroSul&inicio=2026-11-01&fim=2026-11-30");
        var corpo = await r.Content.ReadAsStringAsync();
        Assert.True(r.StatusCode == HttpStatusCode.OK, corpo);
        var c = JsonSerializer.Deserialize<ComparacaoFontesResponse>(corpo, Json)!;
        Assert.NotEmpty(c.Locais); // locais do seed com região R6
        Assert.Equal(c.Locais.Count * 6, c.Resumo.Pentadas);
    }

    [Fact]
    public async Task Atribuicoes_CobremAs21ProvinciasComRegiaoPorValidar()
    {
        var todas = (await _http.GetFromJsonAsync<List<AtribuicaoFonteResponse>>("/api/v1/atribuicoes", Json))!;
        Assert.Equal(21, todas.Select(a => a.Provincia).Distinct().Count());
        Assert.All(todas, a => Assert.False(a.RegiaoValidada));
        Assert.Equal(21, todas.Count(a => a.Papel == PapelFonte.Principal && a.Efectiva));
    }
}
