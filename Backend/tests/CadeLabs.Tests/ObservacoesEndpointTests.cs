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

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", "Host=nao-usado;Database=nao-usado");
        builder.UseSetting("Database:ApplyMigrationsOnStartup", "false");
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<DbContextOptions>();
            services.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(_bd)
                .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)));
        });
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
    private const string Csv = """
        fonte,local,inicio,fim,mm,versao
        CHIRPS,INAMET-LUBANGO,2026-11-01,2026-11-01,12.5,v3-prelim
        CHIRPS,INAMET-LUBANGO,2026-11-02,2026-11-02,,v3-prelim
        CHIRPS,INAMET-LUBANGO,2026-11-03,2026-11-03,0,v3-prelim
        """;

    private readonly ApiFactory _factory = new();
    private HttpClient _http = null!;

    public async Task InitializeAsync()
    {
        await _factory.SemearAsync();
        _http = _factory.CreateClient();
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
        var r = await ImportarAsync("fonte,local,inicio,fim,mm,versao\nNAO-EXISTE,INAMET-LUBANGO,2026-11-01,2026-11-01,1,v1");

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
        Assert.Equal(6, fontes.Count);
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
    public async Task Atribuicoes_CobremAs21ProvinciasComRegiaoPorValidar()
    {
        var todas = (await _http.GetFromJsonAsync<List<AtribuicaoFonteResponse>>("/api/v1/atribuicoes", Json))!;
        Assert.Equal(21, todas.Select(a => a.Provincia).Distinct().Count());
        Assert.All(todas, a => Assert.False(a.RegiaoValidada));
        Assert.Equal(21, todas.Count(a => a.Papel == PapelFonte.Principal && a.Efectiva));
    }
}
