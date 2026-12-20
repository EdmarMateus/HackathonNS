using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Trabalhos;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using Xunit.Abstractions;

namespace CadeLabs.Tests;

/// <summary>
/// Testes de volume num PostgreSQL local (opcionais). Correm só com CADELABS_TESTE_PG definida, por exemplo:
/// CADELABS_TESTE_PG="Host=127.0.0.1;Port=55432;Username=postgres;Password=teste" (docker run postgres:16).
/// Cada execução cria uma base própria (cadelabs_p1e_xxxx) e apaga-a no fim (CADELABS_TESTE_PG_MANTER=1 mantém-na).
/// Só aceita hosts locais: nunca corre contra a base do Render.
/// </summary>
public sealed class FactPostgresAttribute : FactAttribute
{
    private string? _skip;

    /// <summary>Ignorado sem a variável; um Skip explícito tem prioridade.</summary>
    public override string? Skip
    {
        get => _skip ?? (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(PostgresFixture.Variavel))
            ? $"Sem {PostgresFixture.Variavel}: testes de volume em PostgreSQL ignorados." : null);
        set => _skip = value;
    }
}

public class PgApiFactory(string connectionString) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", connectionString);
        builder.UseSetting("Database:ApplyMigrationsOnStartup", "true");
        builder.UseSetting("Database:ArranqueEmSegundoPlano", "false"); // base pronta antes do 1.º pedido, em qualquer ambiente
        builder.UseSetting("DEMO_ENABLED", "true");
        builder.UseSetting("Trabalhos:WorkerActivo", "false");
        builder.UseSetting("Uploads:PedidosPorMinuto", "100000");
        builder.UseSetting("Logging:Formato", "simples");
        builder.UseSetting("Logging:LogLevel:Default", "Warning");
        builder.ConfigureTestServices(services =>
        {
            // Substitui sempre o DbContext (DATABASE_URL, se existir no ambiente, nunca é usada aqui).
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<DbContextOptions>();
            services.AddDbContext<AppDbContext>(o => o.UseNpgsql(connectionString));
        });
    }
}

public class PostgresFixture : IAsyncLifetime
{
    public const string Variavel = "CADELABS_TESTE_PG";
    public const int Estacoes = 16;
    public const int Dias = 12_500;            // 16 × 12 500 = 200 000 linhas diárias
    public static readonly DateOnly Inicio = new(1991, 1, 1);

    public PgApiFactory Factory { get; private set; } = null!;
    public HttpClient Http { get; private set; } = null!;
    public string ConnectionString { get; private set; } = "";
    public TimeSpan TempoPentadas { get; private set; }
    public TimeSpan TempoClimatologia { get; private set; }
    public bool Activo { get; private set; }

    public async Task InitializeAsync()
    {
        var baseCs = Environment.GetEnvironmentVariable(Variavel);
        if (string.IsNullOrWhiteSpace(baseCs)) return;
        var b = new NpgsqlConnectionStringBuilder(baseCs);
        if (b.Host is not ("127.0.0.1" or "localhost" or "::1"))
            throw new InvalidOperationException($"{Variavel} tem de apontar para um PostgreSQL local (host {b.Host} recusado).");
        b.Database = $"cadelabs_p1e_{Guid.NewGuid():N}"[..26];
        ConnectionString = b.ConnectionString;
        Factory = new PgApiFactory(ConnectionString);
        Http = Factory.CreateClient();                         // arranca: migrações + seed
        Http.DefaultRequestHeaders.Add("X-Demo-Perfil", "FuncionarioNossa");
        Activo = true;

        await GravarSeriesAsync();
        Assert.Equal(HttpStatusCode.Accepted, (await Http.PostAsync("/api/v1/trabalhos/recalcular-pentadas", null)).StatusCode);
        var motor = Factory.Services.GetRequiredService<MotorTrabalhos>();
        TempoPentadas = await CorrerUmAsync(motor, TipoTrabalho.RecalcularPentadas);
        TempoClimatologia = await CorrerUmAsync(motor, TipoTrabalho.RecalcularClimatologia);
    }

    /// <summary>200 mil leituras diárias gravadas em SQL, de um ficheiro de uso restrito (não sai nas exportações).</summary>
    private Task<int> GravarSeriesAsync() => NaBaseAsync(async db =>
    {
        var fonte = await db.FontesDados.SingleAsync(f => f.Codigo == "CHIRPS");
        var versao = new VersaoConjuntoDados { FonteDadosId = fonte.Id, Versao = "v3-prelim", Estado = EstadoVersao.Preliminar };
        var locais = Enumerable.Range(0, Estacoes).Select(e => new LocalObservacao
        {
            Tipo = TipoLocalObservacao.Estacao, Codigo = $"PG-EST-{e:00}", Latitude = -9.0 - e * 0.4, Longitude = 14.0 + e * 0.2, Estado = EstadoLocalObservacao.Validado
        }).ToList();
        db.Add(versao);
        db.AddRange(locais);
        db.FicheirosRecebidos.Add(new FicheiroRecebido
        {
            Hash = "volume-200k", Nome = "chirps-200k.csv", Contrato = "observacao_v1", Conteudo = [1], TamanhoBytes = 1,
            RecebidoEm = DateTime.UtcNow, RecebidoPor = "teste", UsoPermitido = UsoPermitido.Restrito
        });
        await db.SaveChangesAsync();
        var n = 0;
        for (var e = 0; e < Estacoes; e++)
        {
            var local = locais[e].Id;
            // 60 % de dias secos, cerca de 3 % em falta e o resto com chuva: determinístico por estação e dia.
            n += await db.Database.ExecuteSqlAsync($"""
                INSERT INTO observacoes_precipitacao ("Id","FonteDadosId","VersaoId","LocalObservacaoId","Inicio","Fim","Granularidade","Milimetros","Qualidade",
                  "IngeridaEm","HashOrigem","HashBruto","EstadoQualidade","UnidadeOriginal","OrigemDados","CreatedAt")
                SELECT gen_random_uuid(), {fonte.Id}, {versao.Id}, {local}, {Inicio} + d, {Inicio} + d, 'Diaria',
                  CASE WHEN v < 60 THEN 0.0 WHEN v < 63 THEN NULL ELSE round(v / 3.0, 1) END,
                  CASE WHEN v BETWEEN 60 AND 62 THEN 'EmFalta' ELSE 'Preliminar' END, now(), 'volume-200k', 'volume-200k', 'Valida', 'mm', 'real', now()
                FROM (SELECT d, ({e} * 31 + d * 17) % 97 AS v FROM generate_series(0, {Dias - 1}) d) x
                """);
        }
        Assert.Equal(Estacoes * Dias, n);
        return n;
    });

    public async Task<TimeSpan> CorrerUmAsync(MotorTrabalhos motor, TipoTrabalho tipo)
    {
        var ids = await motor.ReclamarAsync(1, default);
        Assert.Single(ids);
        using (var s = Factory.Services.CreateScope())
            Assert.Equal(tipo, (await s.ServiceProvider.GetRequiredService<AppDbContext>().Trabalhos.SingleAsync(t => t.Id == ids[0])).Tipo);
        var sw = Stopwatch.StartNew();
        await motor.ExecutarAsync(ids[0], default);
        return sw.Elapsed;
    }

    public async Task<T> NaBaseAsync<T>(Func<AppDbContext, Task<T>> f)
    {
        using var s = Factory.Services.CreateScope();
        return await f(s.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    public async Task DisposeAsync()
    {
        if (!Activo) return;
        if (Environment.GetEnvironmentVariable("CADELABS_TESTE_PG_MANTER") != "1")
            await NaBaseAsync(db => db.Database.EnsureDeletedAsync());
        await Factory.DisposeAsync();
    }
}

[CollectionDefinition("postgres", DisableParallelization = true)]
public class ColeccaoPostgres : ICollectionFixture<PostgresFixture>;

[Collection("postgres")]
public class PostgresVolumeTests
{
    private readonly PostgresFixture pg;
    private readonly ITestOutputHelper saida;

    public PostgresVolumeTests(PostgresFixture pg, ITestOutputHelper saida)
    {
        this.pg = pg;
        this.saida = saida;
        PgHttp = pg.Activo ? pg.Http : null;
    }

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    [FactPostgres]
    public async Task AcumuladoDeJanelaDe30Dias_EmMenosDe100ms_EMapaMedido()
    {
        var localId = await pg.NaBaseAsync(db => db.LocaisObservacao.Where(l => l.Codigo == "PG-EST-03").Select(l => l.Id).SingleAsync());
        var fonteId = await pg.NaBaseAsync(db => db.FontesDados.Where(f => f.Codigo == "CHIRPS").Select(f => f.Id).SingleAsync());
        var janela = $"/api/v1/locais-observacao/{localId}/acumulado?fonteId={fonteId}&inicio=2020-11-01&fim=2020-11-30";
        var mapa = $"/api/v1/mapa/locais?fonteId={fonteId}&inicio=2020-11-01&fim=2020-11-30";
        var a = (await pg.Http.GetFromJsonAsync<AcumuladoJanelaResponse>(janela, Json))!;
        Assert.Equal(30, a.DiasEsperados);

        var tj = await MedirAsync(janela, 30);
        var tm = await MedirAsync(mapa, 10, semCache: true);
        saida.WriteLine($"Janela 30 dias (HTTP, {tj.Count} pedidos): mediana {Mediana(tj):0.0} ms, p95 {P95(tj):0.0} ms, máx {tj.Max():0.0} ms");
        saida.WriteLine($"Mapa 30 dias × {PostgresFixture.Estacoes} estações (sem cache): mediana {Mediana(tm):0.0} ms, p95 {P95(tm):0.0} ms");
        var tc = await MedirAsync(mapa, 10);
        saida.WriteLine($"Mapa com cache: mediana {Mediana(tc):0.0} ms");

        using (var s = pg.Factory.Services.CreateScope())
        {
            var db = s.ServiceProvider.GetRequiredService<AppDbContext>();
            var de = new DateOnly(2020, 11, 1);
            var ate = new DateOnly(2020, 11, 30);
            saida.WriteLine("SQL janela:\n" + db.ObservacoesPrecipitacao.AsNoTracking()
                .Where(o => o.LocalObservacaoId == localId && o.Inicio >= de && o.Inicio <= ate && o.FonteDadosId == fonteId)
                .Select(o => new { o.FonteDadosId, o.LocalObservacaoId, o.VersaoId, o.Inicio, o.Fim, o.Granularidade, o.Milimetros, o.IngeridaEm }).ToQueryString());
        }
        Assert.True(Mediana(tj) < 100 && P95(tj) < 100, $"Janela: mediana {Mediana(tj):0.0} ms, p95 {P95(tj):0.0} ms (orçamento 100 ms).");
    }

    [FactPostgres]
    public async Task PentadasEClimatologia_PreCalculadas_EConsultasPaginadasEExportacaoNoPostgres()
    {
        var pentadas = await pg.NaBaseAsync(db => db.AcumuladosPentada.CountAsync());
        var clima = await pg.NaBaseAsync(db => db.ClimatologiasPentada.CountAsync());
        var comEstatisticas = await pg.NaBaseAsync(db => db.ClimatologiasPentada.CountAsync(c => c.MediaMm != null));
        saida.WriteLine($"Pêntadas: {pentadas}; climatologia: {clima} linhas, {comEstatisticas} com estatísticas (≥ 24 anos completos)");
        Assert.True(pentadas >= PostgresFixture.Estacoes * 72 * 34);
        Assert.Equal(PostgresFixture.Estacoes * 72, clima);
        Assert.True(comEstatisticas > 0);

        var p1 = (await pg.Http.GetFromJsonAsync<PaginaResponse<TrabalhoResponse>>("/api/v1/trabalhos?limite=1", Json))!;
        var p2 = (await pg.Http.GetFromJsonAsync<PaginaResponse<TrabalhoResponse>>($"/api/v1/trabalhos?limite=1&cursor={p1.Cursor}", Json))!;
        Assert.NotEqual(p1.Itens[0].Id, p2.Itens[0].Id);

        var exp = await pg.Http.GetAsync("/api/v1/observacoes/exportar?inicio=2020-01-01&fim=2020-01-31");
        Assert.Equal(HttpStatusCode.OK, exp.StatusCode);
        Assert.Equal((PostgresFixture.Estacoes * 31).ToString(), exp.Headers.GetValues("X-Observacoes-Restritas-Excluidas").Single());

        var localId = await pg.NaBaseAsync(db => db.LocaisObservacao.Where(l => l.Codigo == "PG-EST-00").Select(l => l.Id).SingleAsync());
        var c = (await pg.Http.GetFromJsonAsync<List<ClimatologiaResponse>>($"/api/v1/locais-observacao/{localId}/climatologia", Json))!;
        Assert.Equal(72, c.Count);
        Assert.All(c, x => Assert.InRange(x.AnosComDado, 0, 30));   // só pêntadas completas de 1991–2020 contam
    }

    private static async Task<List<double>> MedirAsync(string url, int n, bool semCache = false)
    {
        var r = new List<double>();
        for (var i = 0; i < n + 3; i++)
        {
            var u = semCache ? $"{url}&_={i}" : url;
            var sw = Stopwatch.StartNew();
            var resp = await PgHttp!.GetAsync(u);
            await resp.Content.ReadAsByteArrayAsync();
            sw.Stop();
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
            if (i >= 3) r.Add(sw.Elapsed.TotalMilliseconds); // as 3 primeiras aquecem (JIT, ligações)
        }
        return r;
    }

    private static HttpClient? PgHttp;
    private static double Mediana(List<double> v) => v.Order().ElementAt(v.Count / 2);
    private static double P95(List<double> v) => v.Order().ElementAt((int)Math.Ceiling(v.Count * 0.95) - 1);
}
