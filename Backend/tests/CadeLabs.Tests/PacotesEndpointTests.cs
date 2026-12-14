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
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit.Abstractions;

namespace CadeLabs.Tests;

/// <summary>Pacote de ficheiros pela API, com o motor de trabalhos conduzido à mão (base em memória).</summary>
/// <summary>Ignorado sem a variável NOSSA_DATASETS (pasta com uma subpasta por província, como entregue pela NOSSA).</summary>
public sealed class FactDatasetsNossaAttribute : FactAttribute
{
    public const string Variavel = "NOSSA_DATASETS";
    public FactDatasetsNossaAttribute()
    {
        if (!Directory.Exists(Environment.GetEnvironmentVariable(Variavel) ?? ""))
            Skip = $"Sem {Variavel}: importação do pacote real da NOSSA ignorada.";
    }
}

public class PacotesEndpointTests(ITestOutputHelper saida) : IAsyncLifetime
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

    private static byte[] Zango => File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fontes", "nossa", "Icolo-e-Bengo", "Zango.csv"));

    /// <summary>O Zango com a latitude trocada numa linha e outro nome (ficheiro diferente).</summary>
    private static byte[] Inconsistente()
    {
        var linhas = Encoding.UTF8.GetString(Zango).Replace("ZANGO,", "OUTRA,").Split('\n');
        linhas[10] = linhas[10].Replace("-9.076019", "-9.176019");
        return Encoding.UTF8.GetBytes(string.Join('\n', linhas));
    }

    private async Task<HttpResponseMessage> EnviarAsync(byte[] zip)
    {
        var conteudo = new ByteArrayContent(zip);
        conteudo.Headers.ContentType = new MediaTypeHeaderValue("application/zip");
        return await _http.PostAsync("/api/v1/lotes/pacote?nome=nossa.zip", conteudo);
    }

    private async Task CorrerFilaAsync()
    {
        var motor = _factory.Services.GetRequiredService<MotorTrabalhos>();
        for (var i = 0; i < 20; i++)
        {
            var ids = await motor.ReclamarAsync(10, default);
            if (ids.Count == 0) break;
            foreach (var id in ids) await motor.ExecutarAsync(id, default);
        }
    }

    private async Task<T> NaBaseAsync<T>(Func<AppDbContext, Task<T>> f)
    {
        using var s = _factory.Services.CreateScope();
        return await f(s.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    [Fact]
    public async Task Pacote_FicheiroInconsistenteRejeitadoSemAfectarOsOutros_ReimportarIdempotente_AceitarGravaSoOsValidados()
    {
        var zip = ZipsTeste.Zip(("dados/Icolo-e-Bengo/Zango.csv", Zango), ("dados/Huila/Outra.csv", Inconsistente()), ("dados/leia-me.pdf", "%PDF-1.4"u8.ToArray()));

        var r = await EnviarAsync(zip);
        Assert.True(r.StatusCode == HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var pacote = (await r.Content.ReadFromJsonAsync<PacoteResponse>(Json))!;
        Assert.Equal(2, pacote.Ficheiros.Count);
        Assert.Contains(pacote.Ficheiros, f => f.Provincia == Provincia.IcoloEBengo && f.Caminho == "Icolo-e-Bengo/Zango.csv");
        Assert.Contains(pacote.Ficheiros, f => f.Provincia == Provincia.Huila);
        Assert.Single(pacote.Ignorados);
        Assert.Equal(TipoTrabalho.ValidarPacote, pacote.Trabalho!.Tipo);

        await CorrerFilaAsync();
        var resumo = (await _http.GetFromJsonAsync<PacoteResponse>($"/api/v1/pacotes/{pacote.Id}/resumo", Json))!;
        Assert.Equal(EstadoPacote.Validado, resumo.Estado);
        Assert.Equal(EstadoTrabalho.Concluido, resumo.Trabalho!.Estado);
        var porFicheiro = resumo.Resumo!.Value.GetProperty("porFicheiro").EnumerateArray().ToList();
        var zango = porFicheiro.Single(f => f.GetProperty("caminho").GetString() == "Icolo-e-Bengo/Zango.csv");
        var outra = porFicheiro.Single(f => f.GetProperty("caminho").GetString() == "Huila/Outra.csv");
        Assert.Equal("Validado", zango.GetProperty("estado").GetString());
        Assert.Equal(0, zango.GetProperty("erros").GetArrayLength());
        Assert.Equal("NOSSA_ESTACOES:ZANGO", zango.GetProperty("codigo").GetString());
        Assert.Equal("1991-01-01", zango.GetProperty("primeira").GetString());
        Assert.Equal("EmQuarentena", outra.GetProperty("estado").GetString());
        Assert.Contains(outra.GetProperty("erros").EnumerateArray(), e => e.GetString()!.StartsWith("COORDENADAS_INCONSISTENTES"));

        // Reimportar o mesmo pacote: o mesmo pacote e os mesmos lotes.
        var de_novo = await EnviarAsync(zip);
        Assert.Equal(HttpStatusCode.OK, de_novo.StatusCode);
        Assert.Equal(pacote.Id, (await de_novo.Content.ReadFromJsonAsync<PacoteResponse>(Json))!.Id);
        Assert.Equal(1, await NaBaseAsync(db => db.LotesPacote.CountAsync()));
        Assert.Equal(2, await NaBaseAsync(db => db.LotesImportacao.CountAsync()));

        // Aceitar: só o Zango; duas vezes não duplica.
        for (var i = 0; i < 2; i++)
        {
            Assert.Equal(HttpStatusCode.Accepted, (await _http.PostAsync($"/api/v1/pacotes/{pacote.Id}/aceitar", null)).StatusCode);
            await CorrerFilaAsync();
        }
        var loteZango = pacote.Ficheiros.Single(f => f.Provincia == Provincia.IcoloEBengo).LoteId;
        var loteOutra = pacote.Ficheiros.Single(f => f.Provincia == Provincia.Huila).LoteId;
        Assert.Equal(70, await NaBaseAsync(db => db.ObservacoesPrecipitacao.CountAsync(o => o.LoteImportacaoId == loteZango)));
        Assert.Equal(0, await NaBaseAsync(db => db.ObservacoesPrecipitacao.CountAsync(o => o.LoteImportacaoId == loteOutra)));
        var local = await NaBaseAsync(db => db.LocaisObservacao.SingleAsync(l => l.Codigo == "NOSSA_ESTACOES:ZANGO"));
        Assert.Equal((EstadoLocalObservacao.PorValidar, Provincia.IcoloEBengo), (local.Estado, local.Provincia));
        Assert.Equal(5.1m, await NaBaseAsync(db => db.ObservacoesPrecipitacao
            .Where(o => o.LoteImportacaoId == loteZango && o.Inicio == new DateOnly(1991, 1, 5)).Select(o => o.Milimetros).SingleAsync()));

        resumo = (await _http.GetFromJsonAsync<PacoteResponse>($"/api/v1/pacotes/{pacote.Id}/resumo", Json))!;
        Assert.Equal(EstadoPacote.Aceite, resumo.Estado);
        Assert.Equal(1, resumo.Resumo!.Value.GetProperty("aceites").GetInt32());
    }

    [Fact]
    public async Task ZerosSuspeitos_FicamComQualidadeSuspeito_ValorInalterado()
    {
        var sb = new StringBuilder("Station Name,Lat.,Lon.,Land Id.,Alt.,Date,Precipitation,\n");
        for (var d = new DateOnly(2000, 11, 1); d <= new DateOnly(2001, 1, 31); d = d.AddDays(1))
            sb.Append($"TESTE_ZEROS,-9.076019,13.422231,AGO,149,{d:yyyy-MM-dd},{(d.Month == 12 ? "0.0" : "4.2")},\n");
        var pacote = (await (await EnviarAsync(ZipsTeste.Zip(("Icolo-e-Bengo/TesteZeros.csv", Encoding.UTF8.GetBytes(sb.ToString())))))
            .Content.ReadFromJsonAsync<PacoteResponse>(Json))!;
        await CorrerFilaAsync();
        await _http.PostAsync($"/api/v1/pacotes/{pacote.Id}/aceitar", null);
        await CorrerFilaAsync();

        var lote = Assert.Single(pacote.Ficheiros).LoteId;
        var porQualidade = await NaBaseAsync(db => db.ObservacoesPrecipitacao.Where(o => o.LoteImportacaoId == lote)
            .GroupBy(o => o.Qualidade).Select(g => new { g.Key, N = g.Count(), Max = g.Max(o => o.Milimetros) }).ToListAsync());
        var suspeitos = porQualidade.Single(q => q.Key == QualidadeObservacao.Suspeito);
        Assert.Equal((31, (decimal?)0m), (suspeitos.N, suspeitos.Max));
        Assert.Equal(61, porQualidade.Single(q => q.Key == QualidadeObservacao.Preliminar).N);
    }

    /// <summary>O pacote real da NOSSA importa sem passos manuais; o resumo sai no output do teste (por estação: período, completude, alertas).</summary>
    [FactDatasetsNossa]
    public async Task PacoteRealDaNossa_ImportaSemPassosManuais()
    {
        var raiz = Environment.GetEnvironmentVariable(FactDatasetsNossaAttribute.Variavel)!;
        var entradas = Directory.GetFiles(raiz, "*.csv", SearchOption.AllDirectories)
            .Select(f => (Path.GetRelativePath(raiz, f).Replace('\\', '/'), File.ReadAllBytes(f))).ToArray();
        var r = await EnviarAsync(ZipsTeste.Zip(entradas));
        Assert.True(r.StatusCode == HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var pacote = (await r.Content.ReadFromJsonAsync<PacoteResponse>(Json))!;
        await CorrerFilaAsync();
        await _http.PostAsync($"/api/v1/pacotes/{pacote.Id}/aceitar", null);
        await CorrerFilaAsync();
        var resumo = (await _http.GetFromJsonAsync<PacoteResponse>($"/api/v1/pacotes/{pacote.Id}/resumo", Json))!;
        saida.WriteLine(JsonSerializer.Serialize(resumo.Resumo, new JsonSerializerOptions { WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
        Assert.Equal(EstadoPacote.Aceite, resumo.Estado);
        Assert.Equal(entradas.Length, resumo.Resumo!.Value.GetProperty("ficheiros").GetInt32());
    }
}
