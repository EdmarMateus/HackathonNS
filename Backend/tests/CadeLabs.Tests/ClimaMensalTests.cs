using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.Demo;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CadeLabs.Tests;

public class ClimaMensalCalculatorTests
{
    private static Dictionary<DateOnly, decimal> Serie(int ano, params (int Mes, int Dia, decimal Mm)[] chuva)
    {
        var s = new Dictionary<DateOnly, decimal>();
        for (var d = new DateOnly(ano, 9, 1); d <= new DateOnly(ano + 1, 6, 30); d = d.AddDays(1)) s[d] = 0m;
        foreach (var (m, dia, mm) in chuva) s[new(m >= 9 ? ano : ano + 1, m, dia)] = mm;
        return s;
    }

    [Fact]
    public void Inicio_ContaTresDiasSeguidos_SoDepoisDe1DeOutubro()
    {
        // A chuva de Setembro não conta, nem para completar os três dias do princípio de Outubro.
        Assert.Equal(new DateOnly(2000, 10, 20), ClimaMensalCalculator.Inicio(Serie(2000, (9, 29, 50), (9, 30, 15), (10, 1, 10), (10, 18, 8), (10, 19, 6), (10, 20, 6)), 2000, 10m));
        // 20 mm espalhados por quatro dias não chegam.
        Assert.Null(ClimaMensalCalculator.Inicio(Serie(2000, (10, 10, 10), (10, 13, 10)), 2000, 10m));
    }

    [Fact]
    public void Inicio_ComDemasiadosDiasEmFalta_NaoSeInventa()
    {
        var s = Serie(2000, (10, 20, 25));
        Assert.NotNull(ClimaMensalCalculator.Inicio(s, 2000, 10m));
        for (var d = 5; d <= 9; d++) s.Remove(new(2000, 10, d));
        Assert.Null(ClimaMensalCalculator.Inicio(s, 2000, 10m)); // 5 de 20 dias: pode ter começado antes
    }

    [Fact]
    public void InicioTipico_MediaEDesvio_ComAnosMinimos()
    {
        var s = Serie(2000, (10, 11, 30)).Concat(Serie(2001, (10, 31, 30)).Where(x => x.Key >= new DateOnly(2001, 9, 1))).ToDictionary(x => x.Key, x => x.Value);
        Assert.Equal(new InicioChuvas(20m, 10m, 2), ClimaMensalCalculator.InicioTipico(s, 2000, 2001, 2, 10m));
        Assert.Null(ClimaMensalCalculator.InicioTipico(s, 2000, 2001, 3, 10m));
    }

    [Fact]
    public void P50_EMedianaDosAnosComDados_EFaltaNaoEZero()
    {
        var anos = new Dictionary<int, decimal?> { [2000] = 10m, [2001] = null, [2002] = 40m, [2003] = 20m, [2004] = 90m };
        Assert.Equal((30m, 4), ClimaMensalCalculator.P50((a, _) => anos[a], 1, 2000, 2004));
        Assert.Equal((null, 0), ClimaMensalCalculator.P50((_, _) => null, 1, 2000, 2004));
        var novembro = Enumerable.Range(1, 28).ToDictionary(d => new DateOnly(2000, 11, d), _ => 1m);
        Assert.Equal(30m, ClimaMensalCalculator.TotalDoMes(novembro, 2000, 11, 10m)); // 2 dias em falta: proporcional
        Assert.Null(ClimaMensalCalculator.TotalDoMes(novembro, 2000, 11, 5m));
    }
}

public class AguaCulturaCalculatorTests
{
    private static readonly NecessidadeAgua N = new(500m, 800m, 10m, [new(30, 1m), new(31, 1m)]);

    [Theory]
    [InlineData(449, SituacaoAgua.Abaixo)]
    [InlineData(450, SituacaoAgua.PoucoAbaixo)]
    [InlineData(500, SituacaoAgua.Dentro)]
    [InlineData(800, SituacaoAgua.Dentro)]
    [InlineData(880, SituacaoAgua.PoucoAcima)]
    [InlineData(881, SituacaoAgua.Acima)]
    public void Situar_NosLimites(int mm, SituacaoAgua esperado) => Assert.Equal(esperado, AguaCulturaCalculator.Situar(mm, N));

    [Fact]
    public void Avaliar_SomaOsMeses_EContaOsAnosForaDoIntervalo()
    {
        // 1 de Novembro + 61 dias = Novembro e Dezembro inteiros. Um ano seco, um bom e um sem dados.
        decimal? Mes(int a, int m) => a switch { 2000 => 200m, 2001 => 400m, _ => null };
        var r = AguaCulturaCalculator.Avaliar(Mes, new(2027, 11, 1), N, 2000, 2002, 2)!;
        Assert.Equal((600m, SituacaoAgua.Dentro, true, 1, 0, 2), (r.TotalMm, r.Situacao, r.ATempo, r.AnosAbaixo, r.AnosAcima, r.Anos));
        Assert.Equal(new DateOnly(2027, 12, 31), r.Colheita);
        Assert.Null(AguaCulturaCalculator.Avaliar(Mes, new(2027, 11, 1), N, 2000, 2002, 3));
    }

    [Theory]
    [InlineData(6, true)]
    [InlineData(7, false)]
    public void Fiavel_NoMaximoUmAnoEmCadaCincoComFalta(int abaixo, bool esperado)
    {
        var c = new ChuvaNoCiclo(new(2027, 11, 1), new(2028, 3, 1), 600m, SituacaoAgua.Dentro, true, abaixo, 0, 30);
        Assert.Equal(esperado, c.Fiavel);
        Assert.False((c with { ATempo = false }).Fiavel);
    }

    [Fact]
    public void Avaliar_ChuvaTardia_NaoChegaATempo_EMesPartidoContaEmProporcao()
    {
        var r = AguaCulturaCalculator.Avaliar((_, m) => m == 12 ? 620m : 0m, new(2027, 11, 1), N, 2000, 2000, 1)!;
        Assert.Equal((SituacaoAgua.Dentro, false), (r.Situacao, r.ATempo));
        // De 15 de Janeiro a 16 de Março: 17 dias de Janeiro; o ano é o seguinte ao da campanha.
        var jan = AguaCulturaCalculator.Avaliar((a, m) => a == 2001 && m == 1 ? 310m : 0m, new(2028, 1, 15), N, 2000, 2000, 1)!;
        Assert.Equal(170m, jan.TotalMm);
    }
}

/// <summary>GET /parcelas/{id}/chuva-mensal: o que o gráfico da parcela e da simulação mostra.</summary>
public class ClimaMensalEndpointTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private readonly ApiFactory _factory = new();
    public Task InitializeAsync() => _factory.SemearAsync();
    public Task DisposeAsync() { _factory.Dispose(); return Task.CompletedTask; }

    private HttpClient Como(string perfil, Guid? agricultor = null)
    {
        var http = _factory.CreateClient();
        http.DefaultRequestHeaders.Add("X-Demo-Perfil", perfil);
        if (agricultor is { } a) http.DefaultRequestHeaders.Add("X-Demo-AgricultorId", a.ToString());
        return http;
    }

    private static async Task<T> Ler<T>(HttpResponseMessage r, HttpStatusCode esperado = HttpStatusCode.OK)
    {
        var corpo = await r.Content.ReadAsStringAsync();
        Assert.True(r.StatusCode == esperado, $"{(int)r.StatusCode}: {corpo}");
        return JsonSerializer.Deserialize<T>(corpo, Json)!;
    }

    /// <summary>Estação em Huíla, de 1991 a 2020, com 30 mm a 21 de Outubro (anos pares) ou a 31 (ímpares) e 5 mm por dia em Janeiro.</summary>
    private async Task EstacaoAsync(double lat, double lon)
    {
        using var s = _factory.Services.CreateScope();
        var db = s.ServiceProvider.GetRequiredService<AppDbContext>();
        var fonte = await db.FontesDados.SingleAsync(f => f.Codigo == "INAMET");
        var versao = new VersaoConjuntoDados { FonteDadosId = fonte.Id, Versao = "teste", Estado = EstadoVersao.Final };
        var local = new LocalObservacao { Tipo = TipoLocalObservacao.Estacao, Codigo = "INAMET-TESTE", Latitude = lat, Longitude = lon, Provincia = Provincia.Huila };
        db.AddRange(versao, local);
        for (var d = new DateOnly(1991, 1, 1); d <= new DateOnly(2021, 12, 31); d = d.AddDays(1))
            db.ObservacoesPrecipitacao.Add(new ObservacaoPrecipitacao
            {
                FonteDadosId = fonte.Id, VersaoId = versao.Id, LocalObservacaoId = local.Id, Inicio = d, Fim = d, Granularidade = Granularidade.Diaria,
                Milimetros = d.Month == 10 && d.Day == (d.Year % 2 == 0 ? 21 : 31) ? 30m : d.Month == 1 ? 5m : 0m,
                Qualidade = QualidadeObservacao.Actualizado, IngeridaEm = DateTime.UtcNow, HashOrigem = "t", HashBruto = "t"
            });
        await db.SaveChangesAsync();
    }

    private async Task<(Guid Agricultor, Guid Parcela)> ParcelaAsync(bool marcar)
    {
        var gestor = Como("Gestor");
        var ag = await Ler<AgricultorResponse>(await gestor.PostAsJsonAsync("/api/v1/agricultores",
            new { nome = "Ana Cliente", email = "ana@exemplo.ao", nif = "009000778LA041", telefone = "923000778" }), HttpStatusCode.Created);
        var fz = await Ler<FazendaResponse>(await gestor.PostAsJsonAsync("/api/v1/fazendas",
            new { agricultorId = ag.Id, nome = "Lavra", areaHectares = 4m, localizacao = new { provincia = "Huila", municipio = "Chipindo" } }), HttpStatusCode.Created);
        var pc = await Ler<ParcelaResponse>(await gestor.PostAsJsonAsync("/api/v1/parcelas",
            new { fazendaId = fz.Id, nome = "Talhão", cultura = "Milho", areaHectares = 2m }), HttpStatusCode.Created);
        if (marcar)
            await Ler<ParcelaResponse>(await Como("Cliente", ag.Id).PutAsJsonAsync($"/api/v1/parcelas/{pc.Id}/geometria",
                new { geometria = JsonDocument.Parse(LocalDemo.Huila.Quadrado(2m)).RootElement }));
        return (ag.Id, pc.Id);
    }

    [Fact]
    public async Task ChuvaMensal_DaEstacaoDeReferencia_ComCoberturaEpocaEFrases()
    {
        await EstacaoAsync(-14.12, 16.45);
        var (ag, pc) = await ParcelaAsync(true);
        var r = await Ler<ClimaMensalResponse>(await Como("Cliente", ag).GetAsync($"/api/v1/parcelas/{pc}/chuva-mensal"));
        Assert.Equal([9, 10, 11, 12, 1, 2, 3, 4, 5, 6, 7, 8], r.Meses.Select(m => m.Mes));
        Assert.Equal((30m, 155m, 0m, 30), (r.Meses[1].P50Mm, r.Meses[4].P50Mm, r.Meses[11].P50Mm, r.Meses[4].Anos));
        Assert.Equal((11, 1, 3, 31), (r.Cobertura!.Inicio.Month, r.Cobertura.Inicio.Day, r.Cobertura.Fim.Month, r.Cobertura.Fim.Day));
        var e = r.Sementeira!;
        Assert.Equal((r.Cobertura.Inicio.Year, "10-21", "10-26", "10-31", 5, 30), (e.Media.Year, $"{e.Inicio:MM-dd}", $"{e.Media:MM-dd}", $"{e.Fim:MM-dd}", e.DesvioDias, e.Anos));
        Assert.Equal(2, r.Frases.Count);
        Assert.Contains("Janeiro", r.Frases[0]);
        Assert.Contains("costumam começar entre 21 de Outubro e 31 de Outubro", r.Frases[1]);
        Assert.False(e.Longe);
        // Nesta série só chove em Janeiro (155 mm) e Outubro: o ciclo do milho fica muito abaixo dos 500 mm da FAO.
        Assert.Equal((500m, 800m, 140, SituacaoAgua.Abaixo, 155m, 30), (r.Agua!.MinMm, r.Agua.MaxMm, r.Agua.CicloDias, r.Agua.Principal.Situacao, r.Agua.Principal.TotalMm, r.Agua.Principal.AnosAbaixo));
        Assert.True(r.Agua.Principal.Coberta);
        Assert.Equal(12, r.Agua.Epocas.Count);
        Assert.Contains(r.Agua.Explicacao, x => x.Contains("não de um mês"));

        var feijao = await Ler<ClimaMensalResponse>(await Como("Cliente", ag).GetAsync($"/api/v1/parcelas/{pc}/chuva-mensal?cultura=Feijao"));
        Assert.Equal(Cultura.Feijao, feijao.Cultura);
        Assert.NotEqual(r.Cobertura.Fim, feijao.Cobertura!.Fim);
        Assert.Equal(HttpStatusCode.NotFound, (await Como("Cliente", Guid.NewGuid()).GetAsync($"/api/v1/parcelas/{pc}/chuva-mensal")).StatusCode);
    }

    [Fact]
    public async Task SemEstacao_MostraOChirps_ENaoInventaAEpoca()
    {
        var (_, pc) = await ParcelaAsync(true);
        var r = await Ler<ClimaMensalResponse>(await Como("Gestor").GetAsync($"/api/v1/parcelas/{pc}/chuva-mensal"));
        Assert.Contains("CHIRPS", r.Fonte);
        Assert.All(r.Meses, m => Assert.NotNull(m.P50Mm));
        Assert.Null(r.Sementeira);
        Assert.InRange(r.Agua!.Principal.TotalMm, 400m, 1200m);
        Assert.Contains("Ainda não há chuva diária", r.Frases[1]);
    }

    [Fact]
    public void AvisoLocal_SoQuandoAParcelaFicaLongeDaEstacaoComEsseNome()
    {
        LocalObservacao[] estacoes = [new() { Codigo = "INAMET-CHIPINDO-VS", Latitude = -13.831388, Longitude = 15.801111 }];
        Assert.Contains("176 km", CadeLabs.Application.Services.ClimaMensalService.AvisoLocal("Chipindo", estacoes, -13.925, 14.175, 50m));
        Assert.Null(CadeLabs.Application.Services.ClimaMensalService.AvisoLocal("Chipindo", estacoes, -13.9, 15.9, 50m));
        Assert.Null(CadeLabs.Application.Services.ClimaMensalService.AvisoLocal("Mapunda", estacoes, -13.925, 14.175, 50m));
    }

    [Fact]
    public async Task ParcelaPorMarcar_Da409()
    {
        var (_, pc) = await ParcelaAsync(false);
        var r = await Como("Gestor").GetAsync($"/api/v1/parcelas/{pc}/chuva-mensal");
        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Contains("PARCELA_POR_MARCAR", await r.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Fazenda_MudaDeLocalizacao()
    {
        var (ag, _) = await ParcelaAsync(false);
        var http = Como("Cliente", ag);
        var f = (await http.GetFromJsonAsync<List<FazendaResponse>>("/api/v1/fazendas", Json))!.Single();
        var r = await Ler<FazendaResponse>(await http.PutAsJsonAsync($"/api/v1/fazendas/{f.Id}",
            new { nome = "Lavra nova", localizacao = new { provincia = "Huila", municipio = "Mapunda", latitude = -14.92, longitude = 13.49, origem = "Informada" } }));
        Assert.Equal(("Lavra nova", "Mapunda", -14.92, 4m), (r.Nome, r.Localizacao.Municipio, (double)r.Localizacao.Latitude!, r.AreaHectares));
        Assert.Equal(HttpStatusCode.BadRequest, (await http.PutAsJsonAsync($"/api/v1/fazendas/{f.Id}", new { localizacao = new { provincia = "Huila", municipio = "Porto Amboim" } })).StatusCode);
    }
}
