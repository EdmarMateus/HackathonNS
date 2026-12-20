using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CadeLabs.Application.Demo;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Subscricao;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;
using CadeLabs.Infrastructure.Persistence;
using CadeLabs.Infrastructure.Persistence.Seed;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace CadeLabs.Tests;

/// <summary>Leitura dos CSV do INAMET: as mesmas regras de tools/inamet_prep.py (A.7).</summary>
public class InametSeederTests : IDisposable
{
    private readonly string _pasta = Directory.CreateTempSubdirectory("inamet-").FullName;
    public void Dispose() => Directory.Delete(_pasta, recursive: true);

    internal static string Escrever(string raiz, string provincia, string ficheiro, params string[] linhas)
    {
        var p = Path.Combine(Directory.CreateDirectory(Path.Combine(raiz, provincia)).FullName, ficheiro);
        File.WriteAllText(p, "Station Name,Lat.,Lon.,Land Id.,Alt.,Date,Precipitation,\n" + string.Join("\n", linhas.Select(l => $"X,-14.905756,13.448329,AGO,1896,{l},")) + "\n\n");
        return p;
    }

    [Theory]
    [InlineData("0", "Actualizado", "Valida", 0.0)]
    [InlineData("300", "Actualizado", "Valida", 300.0)]
    [InlineData("300.1", "Suspeito", "Suspeita", null)]
    [InlineData("-0.5", "Suspeito", "Suspeita", null)]
    [InlineData("abc", "Suspeito", "Suspeita", null)]
    [InlineData("", "EmFalta", "Valida", null)]
    [InlineData("-999", "EmFalta", "Valida", null)]
    [InlineData("nan", "EmFalta", "Valida", null)]
    public void Classificar_FaltaNaoEZero_EImplausivelFicaEmQuarentena(string bruto, string qualidade, string estado, double? mm)
    {
        var x = InametSeeder.Classificar(new(2020, 1, 1), bruto, 300m);
        Assert.Equal((qualidade, estado, (decimal?)mm), (x.Qualidade.ToString(), x.Estado.ToString(), x.Mm));
    }

    [Fact]
    public void Ler_UmaLeituraPorDia_DatasNosDoisFormatos_ESufixoVsEVirtual()
    {
        var f = InametSeeder.Ler(Escrever(_pasta, "Huila", "DongoVS.csv", "1991-01-01,1.5", "02/01/1991,0", "1991-01-04,2", "1991-01-04,3"), 300m);
        Assert.Equal(12_784, f.Leituras.Count);
        Assert.Equal(("INAMET-DONGO-VS", true, Provincia.Huila, 1896d), (f.Codigo, f.Virtual, f.Provincia, f.Altitude));
        Assert.Equal([1.5m, 0m, null, null], f.Leituras.Take(4).Select(x => x.Mm));
        Assert.Equal((QualidadeObservacao.EmFalta, EstadoQualidadeObservacao.Suspeita), (f.Leituras[2].Qualidade, f.Leituras[3].Estado));
        Assert.False(InametSeeder.Ler(Escrever(_pasta, "Huila", "Mapunda.csv", "1991-01-01,1"), 300m).Virtual);
    }

    [Fact]
    public void Versao_DosFicheirosDoRepositorio_EIgualADoScriptPython()
    {
        var pasta = InametSeeder.LocalizarPasta(new ConfigurationBuilder().Build());
        Assert.NotNull(pasta);
        var lidos = Directory.GetFiles(pasta, "*.csv", SearchOption.AllDirectories).Select(p => InametSeeder.Ler(p, 300m)).ToList();
        Assert.Equal((13, 7), (lidos.Count, lidos.Count(f => f.Virtual)));
        // A versão que tools/inamet_prep.py escreveu em tools/out/qualidade.md para estes ficheiros.
        var relatorio = File.ReadAllText(Path.Combine(pasta, "..", "..", "tools", "out", "qualidade.md"));
        Assert.Contains($"`{InametSeeder.Versao(lidos.ToDictionary(f => f.Codigo, f => f.Hash))}`", relatorio);
    }
}

/// <summary>Depois da importação o INAMET decide sozinho, sem ninguém o activar à mão.</summary>
public class InametActivacaoTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private readonly ApiFactory _factory = new();
    public Task InitializeAsync() => _factory.SemearAsync();
    public Task DisposeAsync() { _factory.Dispose(); return Task.CompletedTask; }

    private async Task<bool> Activar(string versao)
    {
        using var s = _factory.Services.CreateScope();
        return await s.ServiceProvider.GetRequiredService<InametSeeder>().ActivarFonteAsync(versao, default);
    }

    [Fact]
    public async Task DepoisDaImportacao_OInametDecide_EADecisaoDoGestorFica()
    {
        Guid estacao;
        using (var s = _factory.Services.CreateScope())
            estacao = (await CoberturaTeste.EstacaoComSerieAsync(s.ServiceProvider.GetRequiredService<AppDbContext>(), "INAMET-TESTE", Provincia.Huila,
                CoberturaTeste.LatHuila, CoberturaTeste.LonHuila, 1)).Id;
        Assert.True(await Activar("v1"));

        var http = _factory.CreateClient();
        http.DefaultRequestHeaders.Add("X-Demo-Perfil", "Gestor");
        foreach (var provincia in new[] { "Huila", "CuanzaSul", "IcoloEBengo" })
        {
            var at = (await http.GetFromJsonAsync<List<AtribuicaoFonteResponse>>($"/api/v1/atribuicoes?provincia={provincia}", Json))!;
            Assert.Equal("INAMET", at.Single(a => a.Papel == PapelFonte.Principal && a.Efectiva).FonteCodigo);
            Assert.All(at.Where(a => a.FonteCodigo is "CHIRPS" or "ERA5"), a => Assert.Equal(PapelFonte.Contingencia, a.Papel));
        }
        var c = (await http.GetFromJsonAsync<ConsensoResponse>($"/api/v1/consenso?provincia=Huila&localId={estacao}&inicio=2025-11-01&fim=2025-11-30", Json))!;
        Assert.NotEmpty(c.Pentadas);
        Assert.All(c.Pentadas, p => Assert.Equal("INAMET", p.Decisora?.FonteCodigo));

        Guid fonte;
        using (var s = _factory.Services.CreateScope())
        {
            var db = s.ServiceProvider.GetRequiredService<AppDbContext>();
            var f = await db.FontesDados.SingleAsync(x => x.Codigo == "INAMET");
            Assert.Equal((true, PapelFonte.Principal), (f.Activa, f.Papel));
            fonte = f.Id;
            Assert.Single(await db.RegistosAuditoria.Where(r => r.EntidadeId == f.Id && r.Detalhe.Contains("ativado pelo sistema após importação, versão v1")).ToListAsync());
        }

        // Um Gestor desactiva-a: o arranque seguinte, com os mesmos dados, respeita a decisão. Dados novos voltam a activá-la.
        Assert.Equal(HttpStatusCode.OK, (await http.PutAsJsonAsync($"/api/v1/fontes/{fonte}/estado", new { activa = false, motivo = "Em verificação." })).StatusCode);
        Assert.False(await Activar("v1"));
        Assert.False((await http.GetFromJsonAsync<List<FonteResponse>>("/api/v1/fontes", Json))!.Single(f => f.Codigo == "INAMET").Activa);
        Assert.True(await Activar("v2"));
    }
}

/// <summary>Importação completa num PostgreSQL local (opcional, ver <see cref="FactPostgresAttribute"/>): base própria, apagada no fim.</summary>
public class InametSeederPostgresTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private readonly string _bd = $"cadelabs_inamet_{Guid.NewGuid():N}"[..28];
    private readonly string _copia = Directory.CreateTempSubdirectory("inamet-pg-").FullName;
    private string _admin = "";
    private Fabrica? _factory;

    private sealed class Fabrica(string ligacao, string pasta) : PgApiFactory(ligacao)
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.UseSetting("Inamet:Pasta", pasta);
        }
    }

    public async Task InitializeAsync()
    {
        _admin = Environment.GetEnvironmentVariable(PostgresFixture.Variavel) ?? "";
        if (_admin.Length == 0) return;
        var b = new NpgsqlConnectionStringBuilder(_admin);
        Assert.Contains(b.Host, new[] { "localhost", "127.0.0.1" });
        await Admin($"CREATE DATABASE {_bd}");
        b.Database = _bd;
        var origem = InametSeeder.LocalizarPasta(new ConfigurationBuilder().Build())!;
        foreach (var f in Directory.GetFiles(origem, "*.csv", SearchOption.AllDirectories))
        {
            var destino = Path.Combine(_copia, Path.GetRelativePath(origem, f));
            Directory.CreateDirectory(Path.GetDirectoryName(destino)!);
            File.Copy(f, destino);
        }
        _factory = new Fabrica(b.ConnectionString, _copia);
        _ = _factory.CreateClient(); // migrações e seed
    }

    public async Task DisposeAsync()
    {
        Directory.Delete(_copia, recursive: true);
        if (_factory is null) return;
        await _factory.DisposeAsync();
        NpgsqlConnection.ClearAllPools();
        await Admin($"DROP DATABASE {_bd} WITH (FORCE)");
    }

    private async Task Admin(string sql)
    {
        await using var c = new NpgsqlConnection(_admin);
        await c.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, c);
        await cmd.ExecuteNonQueryAsync();
    }

    private async Task<IReadOnlyDictionary<string, int>> Importar()
    {
        using var s = _factory!.Services.CreateScope();
        return await s.ServiceProvider.GetRequiredService<InametSeeder>().ImportarAsync(default);
    }

    private static async Task<T> Ler<T>(HttpResponseMessage r, HttpStatusCode esperado = HttpStatusCode.OK)
    {
        var corpo = await r.Content.ReadAsStringAsync();
        Assert.True(r.StatusCode == esperado, $"{(int)r.StatusCode}: {corpo}");
        return JsonSerializer.Deserialize<T>(corpo, Json)!;
    }

    [FactPostgres]
    public async Task Importa_SemDuplicar_SoOFicheiroMudado_EAMapundaFicaReferenciaMedida()
    {
        // As duas instâncias do Render partilham a base: em simultâneo também não duplica.
        var ao = await Task.WhenAll(Importar(), Importar());
        Assert.Equal(13 * 12_784, ao.Sum(x => x.Values.Sum()));
        Assert.All((await Importar()).Values, n => Assert.Equal(0, n));
        using (var sf = _factory!.Services.CreateScope()) // activada uma só vez, apesar das três importações
        {
            var db = sf.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.True((await db.FontesDados.SingleAsync(f => f.Codigo == "INAMET")).Activa);
            Assert.Equal(1, await db.RegistosAuditoria.CountAsync(r => r.Detalhe.Contains("ativado pelo sistema após importação")));
        }

        // Simular junto à Mapunda (Lubango): estação medida, com o CHIRPS como comparação histórica.
        var local = new LocalDemo(Provincia.Huila, "Mapunda", -14.92, 13.47);
        var gestor = _factory!.CreateClient();
        gestor.DefaultRequestHeaders.Add("X-Demo-Perfil", "Gestor");
        var ag = await Ler<AgricultorResponse>(await gestor.PostAsJsonAsync("/api/v1/agricultores",
            new { nome = "[DEMO] Ana", email = "ana@exemplo.ao", nif = "009000778LA041", telefone = "923000778" }), HttpStatusCode.Created);
        var fz = await Ler<FazendaResponse>(await gestor.PostAsJsonAsync("/api/v1/fazendas",
            new { agricultorId = ag.Id, nome = "Lavra", areaHectares = 4m, localizacao = new { provincia = "Huila", municipio = "Mapunda" } }), HttpStatusCode.Created);
        var pc = await Ler<ParcelaResponse>(await gestor.PostAsJsonAsync("/api/v1/parcelas",
            new { fazendaId = fz.Id, nome = "Milho", cultura = "Milho", areaHectares = 2m }), HttpStatusCode.Created);
        var http = _factory.CreateClient();
        http.DefaultRequestHeaders.Add("X-Demo-Perfil", "Cliente");
        http.DefaultRequestHeaders.Add("X-Demo-AgricultorId", ag.Id.ToString());
        await Ler<ParcelaResponse>(await http.PutAsJsonAsync($"/api/v1/parcelas/{pc.Id}/geometria", new { geometria = JsonDocument.Parse(local.Quadrado(2m)).RootElement }));
        var r = (await Ler<CotacaoResponse>(await http.PostAsJsonAsync("/api/v1/cotacoes", new { parcelaId = pc.Id }))).Referencia!;
        Assert.Equal(("INAMET-MAPUNDA", TipoFonteChuva.Estacao, false, "INAMET-MAPUNDA (estação medida)"), (r.Codigo, r.Tipo, r.Virtual, r.FontePrincipal));
        Assert.NotEqual(EstadoConfirmacao.Indisponivel, r.EstadoConfirmacao);
        Assert.StartsWith("GGPN", r.Confirmacao);
        Assert.StartsWith("CHIRPS (diferença de PE", r.ComparacaoHistorica);
        var zona = await Ler<ZonaParcelaResponse>(await http.GetAsync($"/api/v1/parcelas/{pc.Id}/zona"));
        Assert.Equal(("INAMET-MAPUNDA", false), (zona.Referencia!.Codigo, zona.Referencia.Virtual));

        // Um CSV corrigido: só essa estação volta a entrar, e um dia que passou a estar em falta deixa de contar.
        var csv = Path.Combine(_copia, "Huila", "Mapunda.csv");
        var linhas = await File.ReadAllLinesAsync(csv);
        Assert.EndsWith("1991-01-01,0.0,", linhas[1]);
        linhas[1] = linhas[1].Replace(",0.0,", ",,");
        await File.WriteAllLinesAsync(csv, linhas);
        var depois = await Importar();
        Assert.Equal(("INAMET-MAPUNDA", 12_784), (Assert.Single(depois, x => x.Value > 0).Key, depois["INAMET-MAPUNDA"]));
        using var s = _factory.Services.CreateScope();
        var id = await s.ServiceProvider.GetRequiredService<AppDbContext>().LocaisObservacao.Where(l => l.Codigo == "INAMET-MAPUNDA").Select(l => l.Id).SingleAsync();
        var serie = await s.ServiceProvider.GetRequiredService<IRiscoRepository>().SerieDiariaAsync(id, new(1991, 1, 1), new(1991, 1, 2), default);
        Assert.Equal([new DateOnly(1991, 1, 2)], serie.Keys);
    }
}
