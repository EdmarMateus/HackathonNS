using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Parametros;
using CadeLabs.Application.Services;
using CadeLabs.Domain.ValueObjects;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Infrastructure.Persistence;
using CadeLabs.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CadeLabs.Tests;

/// <summary>Estações com série para os testes da API (a cobertura mínima por omissão pede uma estação validada com série).</summary>
public static class CoberturaTeste
{
    /// <summary>Mapunda (Huíla), a cerca de 12 km da lavra do fluxo demo.</summary>
    public const double LatHuila = -14.905756, LonHuila = 13.448329;

    /// <summary>Estação com uma série diária completa de <paramref name="anos"/> anos até 2025-12-31 (fonte NOSSA_ESTACOES).</summary>
    public static async Task<LocalObservacao> EstacaoComSerieAsync(AppDbContext db, string codigo, Provincia provincia, double lat, double lon,
        int anos, EstadoLocalObservacao estado = EstadoLocalObservacao.Validado, int diasSuspeitos = 0)
    {
        var fonte = await db.FontesDados.FirstAsync(f => f.Codigo == PacotesSeed.FonteNossa);
        var versao = await db.VersoesConjuntoDados.FirstOrDefaultAsync(v => v.FonteDadosId == fonte.Id && v.Versao == "teste-cobertura");
        if (versao is null)
        {
            versao = new VersaoConjuntoDados { FonteDadosId = fonte.Id, Versao = "teste-cobertura" };
            db.VersoesConjuntoDados.Add(versao);
        }
        var local = new LocalObservacao
        {
            Tipo = TipoLocalObservacao.Estacao, Codigo = codigo, Latitude = lat, Longitude = lon, Provincia = provincia,
            Regiao = CatalogoProvincias.RegiaoClimatica(provincia), Estado = estado
        };
        db.LocaisObservacao.Add(local);
        var fim = new DateOnly(2025, 12, 31);
        var i = 0;
        for (var d = fim.AddYears(-anos).AddDays(1); d <= fim; d = d.AddDays(1), i++)
            db.ObservacoesPrecipitacao.Add(new ObservacaoPrecipitacao
            {
                FonteDadosId = fonte.Id, VersaoId = versao.Id, LocalObservacaoId = local.Id, Inicio = d, Fim = d,
                Granularidade = Granularidade.Diaria, Milimetros = 1m,
                Qualidade = i < diasSuspeitos ? QualidadeObservacao.Suspeito : QualidadeObservacao.Preliminar,
                IngeridaEm = DateTime.UtcNow, HashOrigem = "teste", HashBruto = "teste"
            });
        await db.SaveChangesAsync();
        return local;
    }

    /// <summary>Uma estação validada com 12 anos de série em Huíla, perto da lavra do fluxo demo.</summary>
    public static async Task EstacaoHuilaAsync(ApiFactory factory)
    {
        using var s = factory.Services.CreateScope();
        await EstacaoComSerieAsync(s.ServiceProvider.GetRequiredService<AppDbContext>(), "TESTE-MAPUNDA", Provincia.Huila, LatHuila, LonHuila, 12);
    }
}

/// <summary>Importa um pacote (zip) pela API e aceita-o, com o motor de trabalhos conduzido à mão.</summary>
public static class PacotesTeste
{
    public static async Task ImportarEAceitarAsync(ApiFactory factory, (string Caminho, byte[] Bytes)[] entradas)
    {
        var http = factory.CreateClientFuncionario();
        var conteudo = new ByteArrayContent(ZipsTeste.Zip(entradas));
        conteudo.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/zip");
        var r = await http.PostAsync("/api/v1/lotes/pacote?nome=nossa.zip", conteudo);
        Assert.True(r.StatusCode == HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var id = JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetGuid();
        await CorrerFilaAsync(factory);
        Assert.True((await http.PostAsync($"/api/v1/pacotes/{id}/aceitar", null)).IsSuccessStatusCode);
        await CorrerFilaAsync(factory);
    }

    private static async Task CorrerFilaAsync(ApiFactory factory)
    {
        var motor = factory.Services.GetRequiredService<CadeLabs.Application.Trabalhos.MotorTrabalhos>();
        for (var i = 0; i < 200; i++)
        {
            var ids = await motor.ReclamarAsync(10, default);
            if (ids.Count == 0) break;
            foreach (var id in ids) await motor.ExecutarAsync(id, default);
        }
    }
}

/// <summary>Estado de cobertura (funções puras): os quatro cenários, alertas e códigos da verificação.</summary>
public class CoberturaCalculatorTests
{
    private static readonly MinimosCobertura M = new(10m, 80m, 50m, 5m, EstadoCobertura.EstacaoParcial);

    private static LocalObservacao Estacao(EstadoLocalObservacao estado = EstadoLocalObservacao.Validado) =>
        new() { Tipo = TipoLocalObservacao.Estacao, Codigo = "E1", Provincia = Provincia.Huila, Estado = estado };

    private static SerieEstacao Serie(int anos, decimal completude = 1m, int suspeitos = 0)
    {
        var fim = new DateOnly(2025, 12, 31);
        var inicio = fim.AddYears(-anos).AddDays(1);
        var dias = fim.DayNumber - inicio.DayNumber + 1;
        return new SerieEstacao(Guid.NewGuid(), inicio, fim, (int)(dias * completude), dias, suspeitos);
    }

    public enum Cenario { Nada, SoGrelha, EstacaoValidada, SerieCurta }

    [Theory]
    [InlineData(Cenario.Nada, EstadoCobertura.SemDados, CoberturaCalculator.ZonaSemCobertura)]
    [InlineData(Cenario.SoGrelha, EstadoCobertura.SoGrelha, CoberturaCalculator.ZonaSoGrelha)]
    [InlineData(Cenario.EstacaoValidada, EstadoCobertura.EstacaoParcial, null)]
    [InlineData(Cenario.SerieCurta, EstadoCobertura.SoGrelha, CoberturaCalculator.ZonaSoGrelha)]
    public void QuatroCenarios(Cenario cenario, EstadoCobertura esperado, string? codigo)
    {
        var estacoes = cenario switch
        {
            Cenario.EstacaoValidada => [CoberturaCalculator.AvaliarEstacao(Estacao(), Serie(12), M)],
            Cenario.SerieCurta => [CoberturaCalculator.AvaliarEstacao(Estacao(), Serie(3), M)],
            _ => new List<EstacaoAvaliada>()
        };
        var celulas = cenario == Cenario.Nada ? 0 : 1;
        var z = CoberturaCalculator.AvaliarZona("Huíla", estacoes, celulas, false, M);
        Assert.Equal(esperado, z.Estado);
        Assert.NotEmpty(z.Porque);
        Assert.NotEmpty(z.OQueFalta);

        var v = CoberturaCalculator.Verificar("Huíla", z, M, ("E1", 10));
        Assert.Equal(codigo, v.Codigo);
        Assert.Equal(codigo is null, v.Cumpre);
        if (cenario == Cenario.SerieCurta)
            Assert.Contains(z.OQueFalta, f => f.Contains("Série de 3 anos") && f.Contains("mínimo é 10"));
    }

    [Fact]
    public void CompletudeBaixa_PorValidar_NaoContam_SuspensaEComSuspeitosDaoAlerta()
    {
        Assert.False(CoberturaCalculator.AvaliarEstacao(Estacao(), Serie(12, 0.5m), M).Conta);
        Assert.False(CoberturaCalculator.AvaliarEstacao(Estacao(EstadoLocalObservacao.PorValidar), Serie(12), M).Conta);
        Assert.Contains("suspensa", CoberturaCalculator.AvaliarEstacao(Estacao(EstadoLocalObservacao.Suspensa), Serie(12), M).AlertaQualidade);
        var suspeita = CoberturaCalculator.AvaliarEstacao(Estacao(), Serie(12, 1m, 2000), M);
        Assert.True(suspeita.Conta); // o alerta junta-se ao estado, não o muda
        Assert.Contains("suspeitos", suspeita.AlertaQualidade);
        var z = CoberturaCalculator.AvaliarZona("Huíla", [suspeita], 1, false, M);
        Assert.Equal(EstadoCobertura.EstacaoParcial, z.Estado);
        Assert.Single(z.Alertas);
        Assert.Equal(EstadoCobertura.Calibrada, CoberturaCalculator.AvaliarZona("Huíla", [suspeita], 1, true, M).Estado);
    }

    [Fact]
    public void EstacaoLonge_DaEstacaoForaDoRaio_ComODistancia()
    {
        var z = CoberturaCalculator.AvaliarZona("Huíla", [CoberturaCalculator.AvaliarEstacao(Estacao(), Serie(12), M)], 1, false, M);
        var v = CoberturaCalculator.Verificar("Huíla", z, M, ("E1", 80.4));
        Assert.Equal(CoberturaCalculator.EstacaoForaDoRaio, v.Codigo);
        Assert.Contains("80,4 km", v.Mensagem.Replace('.', ','));
        // Com o mínimo em Só grelha, a distância não conta.
        Assert.True(CoberturaCalculator.Verificar("Huíla", z, M with { MinimoVenda = EstadoCobertura.SoGrelha }, ("E1", 80.4)).Cumpre);
    }
}

/// <summary>Cobertura pela API: mapa (21 zonas, 17 polígonos), estado que sobe com uma estação nova, proposta bloqueada.</summary>
public class CoberturaZonasEndpointTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private readonly ApiFactory _factory = new() { ImportacaoEmMassa = true };

    public Task InitializeAsync() => _factory.SemearAsync();
    public Task DisposeAsync() { _factory.Dispose(); return Task.CompletedTask; }

    private HttpClient Cliente(string perfil = "Gestor")
    {
        var http = _factory.CreateClient();
        http.DefaultRequestHeaders.Add("X-Demo-Perfil", perfil);
        return http;
    }

    private async Task<LocalObservacao> EstacaoAsync(string codigo, Provincia p, double lat, double lon, int anos)
    {
        using var s = _factory.Services.CreateScope();
        return await CoberturaTeste.EstacaoComSerieAsync(s.ServiceProvider.GetRequiredService<AppDbContext>(), codigo, p, lat, lon, anos);
    }

    [Fact]
    public async Task Mapa_21Zonas_17Poligonos_4Pontos_AtribuicaoEETag()
    {
        var http = Cliente("Operador"); // fecho T6: leitura só Gestor e Operador (antes: qualquer autenticado)
        var r = await http.GetAsync("/api/v1/cobertura/mapa?nivel=provincia");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal("application/geo+json", r.Content.Headers.ContentType!.MediaType);
        var etag = r.Headers.ETag!.Tag;
        using var doc = JsonDocument.Parse(await r.Content.ReadAsStringAsync());
        var raiz = doc.RootElement;
        Assert.Equal("FeatureCollection", raiz.GetProperty("type").GetString());
        Assert.Contains("geoBoundaries", raiz.GetProperty("atribuicao").GetString());
        var features = raiz.GetProperty("features").EnumerateArray().ToList();
        Assert.Equal(21, features.Count);

        string Tipo(JsonElement f) => f.GetProperty("geometry").GetProperty("type").GetString()!;
        string Codigo(JsonElement f) => f.GetProperty("properties").GetProperty("codigo").GetString()!;
        Assert.Equal(17, features.Count(f => Tipo(f) is "Polygon" or "MultiPolygon"));
        Assert.Equal(["Cuando", "Cubango", "IcoloEBengo", "MoxicoLeste"], features.Where(f => Tipo(f) == "Point").Select(Codigo).Order());
        Assert.Equal(["Luanda", "Moxico"], features.Where(f => f.GetProperty("properties").GetProperty("limiteAnterior2024").GetBoolean())
            .Select(Codigo).Order());
        var huila = features.Single(f => Codigo(f) == "Huila").GetProperty("properties");
        foreach (var campo in new[] { "nome", "estado", "corToken", "numeroEstacoes", "anosDeSerie", "distanciaEstacaoMaisProximaKm", "vendavel", "ultimaActualizacao" })
            Assert.True(huila.TryGetProperty(campo, out _), campo);
        Assert.Equal("so_grelha", huila.GetProperty("corToken").GetString());

        // Mesma resposta, mesmo ETag: 304 sem corpo.
        var pedido = new HttpRequestMessage(HttpMethod.Get, "/api/v1/cobertura/mapa");
        pedido.Headers.IfNoneMatch.Add(new System.Net.Http.Headers.EntityTagHeaderValue(etag));
        Assert.Equal(HttpStatusCode.NotModified, (await http.SendAsync(pedido)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await http.GetAsync("/api/v1/cobertura/mapa?nivel=municipio")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync("/api/v1/cobertura/resumo")).StatusCode);
    }

    [Fact]
    public async Task EstacaoNova_FazAProvinciaSubir_SemTocarEmCodigo()
    {
        var http = Cliente("Operador");
        var antes = (await http.GetFromJsonAsync<CoberturaResumoResponse>("/api/v1/cobertura/resumo", Json))!;
        Assert.Equal(21, antes.Provincias.Count);
        Assert.Equal(21, antes.PorEstado["SoGrelha"]); // o seed tem uma célula CHIRPS por província e nenhuma estação com série
        Assert.Equal(EstadoCobertura.EstacaoParcial, antes.MinimoParaVender);
        Assert.False(antes.Provincias.Single(p => p.Codigo == "Huila").Vendavel);

        await EstacaoAsync("TESTE-CURTA", Provincia.Huila, -14.6, 15.7, 3); // série curta: não chega
        await EstacaoAsync("TESTE-MAPUNDA", Provincia.Huila, CoberturaTeste.LatHuila, CoberturaTeste.LonHuila, 12);

        var depois = (await http.GetFromJsonAsync<CoberturaResumoResponse>("/api/v1/cobertura/resumo", Json))!;
        var huila = depois.Provincias.Single(p => p.Codigo == "Huila");
        Assert.Equal((EstadoCobertura.EstacaoParcial, "parcial", true), (huila.Estado, huila.CorToken, huila.Vendavel));
        Assert.Equal(1, depois.PorEstado["EstacaoParcial"]);

        var zona = (await http.GetFromJsonAsync<ZonaCoberturaResponse>("/api/v1/cobertura/zonas/Huíla", Json))!;
        Assert.Equal(EstadoCobertura.EstacaoParcial, zona.Estado);
        Assert.True(zona.TemPoligono);
        Assert.Contains(zona.Estacoes, e => e is { Codigo: "TESTE-MAPUNDA", Conta: true, DentroDoPoligono: true, AnosDeSerie: 12m, CompletudePct: 100m });
        Assert.Contains(zona.Estacoes, e => e.Codigo == "TESTE-CURTA" && !e.Conta && e.Motivos.Any(m => m.Contains("Série de 3 anos")));
        Assert.Contains(zona.OQueFaltaParaSubir, f => f.Contains("TODO(P11b)"));
        Assert.Contains(zona.Porque, p => p.Contains("TESTE-MAPUNDA"));
        Assert.Equal(10m, zona.Minimos.AnosSerieMin);

        // Estação declarada em Huíla mas fora do polígono: só um aviso, o estado mantém-se.
        await EstacaoAsync("TESTE-FORA", Provincia.Huila, -12.776, 15.739, 12); // ponto no Huambo
        zona = (await http.GetFromJsonAsync<ZonaCoberturaResponse>("/api/v1/cobertura/zonas/Huila", Json))!;
        Assert.Equal(EstadoCobertura.EstacaoParcial, zona.Estado);
        Assert.Contains(zona.Avisos, a => a.Contains("TESTE-FORA") && a.Contains("fora do polígono"));

        var icolo = (await http.GetFromJsonAsync<ZonaCoberturaResponse>("/api/v1/cobertura/zonas/IcoloEBengo", Json))!;
        Assert.False(icolo.TemPoligono);
        Assert.Contains(icolo.Avisos, a => a.Contains("não tem polígono próprio"));
        Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync("/api/v1/cobertura/zonas/Atlantida")).StatusCode);
    }

    [Fact]
    public async Task Proposta_BloqueadaSemCobertura_ExplicaPorque_DepoisPassa()
    {
        var gestor = Cliente();
        // Só grelha em Huíla: a proposta do fluxo demo é recusada com ZONA_SO_GRELHA e o que falta.
        var r = await gestor.PostAsync("/api/v1/demo/fluxo/Seca", null);
        var corpo = System.Text.RegularExpressions.Regex.Unescape(await r.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.UnprocessableEntity, r.StatusCode); // fecho T6: 422
        Assert.Contains(CoberturaCalculator.ZonaSoGrelha, corpo);
        Assert.Contains("só temos dados de satélite", corpo);
        Assert.Contains("Falta: Validar uma estação", corpo);

        // Estação com série, mas a 200 km da lavra: ESTACAO_FORA_DO_RAIO, com a distância.
        // (um cenário diferente em cada chamada: a base em memória não apaga a demo anterior do mesmo cenário)
        await EstacaoAsync("TESTE-LONGE", Provincia.Huila, -13.735556, 15.071111, 12);
        r = await gestor.PostAsync("/api/v1/demo/fluxo/Divergencia", null);
        corpo = await r.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.UnprocessableEntity, r.StatusCode);
        Assert.Contains(CoberturaCalculator.EstacaoForaDoRaio, corpo);
        Assert.Contains("TESTE-LONGE", corpo);

        // Fecho T6: a cotação responde, mas não é elegível; o código vem em motivosRecusa.
        var cotacao = await CotarParcelaDemoAsync(gestor);
        Assert.False(cotacao.Elegivel);
        Assert.Null(cotacao.Premio);
        Assert.Contains(cotacao.MotivosRecusa, a => a.StartsWith(CoberturaCalculator.EstacaoForaDoRaio));

        // Estação perto: a proposta passa e o fluxo termina pago.
        await CoberturaTeste.EstacaoHuilaAsync(_factory);
        r = await gestor.PostAsync("/api/v1/demo/fluxo/ExcessoChuva", null);
        Assert.True(r.StatusCode == HttpStatusCode.OK, await r.Content.ReadAsStringAsync());
    }

    private async Task<CotacaoResponse> CotarParcelaDemoAsync(HttpClient http)
    {
        using var s = _factory.Services.CreateScope();
        var db = s.ServiceProvider.GetRequiredService<AppDbContext>();
        var parcela = await db.Parcelas.OrderByDescending(p => p.CreatedAt).FirstAsync();
        var r = await http.PostAsJsonAsync("/api/v1/cotacoes", new { parcelaId = parcela.Id, dataSementeira = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1) });
        var corpo = await r.Content.ReadAsStringAsync();
        Assert.True(r.IsSuccessStatusCode, corpo);
        return JsonSerializer.Deserialize<CotacaoResponse>(corpo, Json)!;
    }

    /// <summary>
    /// Aceitação com o pacote real da NOSSA (NOSSA_DATASETS): importado e com as estações validadas pelo Gestor,
    /// Cuanza Sul, Huíla e Icolo e Bengo ficam EstacaoParcial.
    /// </summary>
    [FactDatasetsNossa]
    public async Task PacoteRealDaNossa_TresProvinciasEmEstacaoParcial()
    {
        var raiz = Environment.GetEnvironmentVariable(FactDatasetsNossaAttribute.Variavel)!;
        var entradas = Directory.GetFiles(raiz, "*.csv", SearchOption.AllDirectories)
            .Select(f => (Path.GetRelativePath(raiz, f).Replace('\\', '/'), File.ReadAllBytes(f))).ToArray();
        await PacotesTeste.ImportarEAceitarAsync(_factory, entradas);

        var gestor = Cliente();
        var estacoes = (await gestor.GetFromJsonAsync<List<EstacaoNossaResponse>>("/api/v1/estacoes/nossa?estado=PorValidar", Json))!;
        Assert.NotEmpty(estacoes);
        foreach (var e in estacoes)
            Assert.Equal(HttpStatusCode.OK, (await gestor.PutAsJsonAsync($"/api/v1/estacoes/{e.Id}/estado",
                new { estado = "Validado", motivo = "Coordenadas conferidas com a NOSSA." })).StatusCode);

        var resumo = (await gestor.GetFromJsonAsync<CoberturaResumoResponse>("/api/v1/cobertura/resumo", Json))!;
        foreach (var codigo in new[] { "CuanzaSul", "Huila", "IcoloEBengo" })
            Assert.Equal(EstadoCobertura.EstacaoParcial, resumo.Provincias.Single(p => p.Codigo == codigo).Estado);
    }
}


/// <summary>Fecho T6: ZONA_SEM_COBERTURA, COBERTURA_ACEITA_SO_GRELHA, avisos de zona, recursosEmFalta, nEstacoes e perfis.</summary>
public class FechoCoberturaTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private readonly ApiFactory _factory = new() { ImportacaoEmMassa = true };

    public Task InitializeAsync() => _factory.SemearAsync();
    public Task DisposeAsync() { _factory.Dispose(); return Task.CompletedTask; }

    private HttpClient Como(string perfil)
    {
        var http = _factory.CreateClient();
        http.DefaultRequestHeaders.Add("X-Demo-Perfil", perfil);
        if (perfil == "Cliente") http.DefaultRequestHeaders.Add("X-Demo-AgricultorId", Guid.NewGuid().ToString());
        return http;
    }

    private async Task<VerificacaoCobertura> VerificarAsync(Provincia p, double? lat = null, double? lon = null)
    {
        using var s = _factory.Services.CreateScope();
        return await s.ServiceProvider.GetRequiredService<ICoberturaService>().VerificarAsync(
            new Localizacao { Provincia = p, Municipio = "M", Latitude = lat, Longitude = lon }, CancellationToken.None);
    }

    private async Task SemCelulasAsync(Provincia p)
    {
        using var s = _factory.Services.CreateScope();
        var db = s.ServiceProvider.GetRequiredService<AppDbContext>();
        db.LocaisObservacao.RemoveRange(db.LocaisObservacao.Where(l => l.Provincia == p));
        await db.SaveChangesAsync();
    }

    private async Task DefinirAsync(string codigo, decimal valor)
    {
        var r = await Como("Gestor").PutAsJsonAsync($"/api/v1/parametros/{codigo}", new { valor, motivo = "Teste do fecho T6." });
        Assert.True(r.IsSuccessStatusCode, await r.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task SemDados_ZonaSemCobertura()
    {
        await SemCelulasAsync(Provincia.Namibe);
        var v = await VerificarAsync(Provincia.Namibe);
        Assert.Equal((false, CoberturaCalculator.ZonaSemCobertura, EstadoCobertura.SemDados), (v.Cumpre, v.Codigo, v.Estado));
        var zona = (await Como("Operador").GetFromJsonAsync<ZonaCoberturaResponse>("/api/v1/cobertura/zonas/Namibe", Json))!;
        Assert.Equal(EstadoCobertura.SemDados, zona.Estado);
        Assert.Contains(zona.RecursosEmFalta!, r => r.Endpoint == "/api/v1/observacoes/importar");
        Assert.Contains(zona.RecursosEmFalta!, r => r.Endpoint == "/api/v1/ficheiros-dados"); // F1: o formulário substitui o pacote
    }

    [Fact]
    public async Task SoGrelha_BloqueiaPorOmissao_EPassaComAceitaSoGrelha()
    {
        var v = await VerificarAsync(Provincia.Huila);
        Assert.Equal((EstadoCobertura.SoGrelha, CoberturaCalculator.ZonaSoGrelha), (v.Estado, v.Codigo));
        var zona = (await Como("Gestor").GetFromJsonAsync<ZonaCoberturaResponse>("/api/v1/cobertura/zonas/Huila", Json))!;
        Assert.Equal(["/api/v1/ficheiros-dados", "/api/v1/estacoes/{id}/estado"], zona.RecursosEmFalta!.Select(r => r.Endpoint));

        await DefinirAsync(CodigosParametros.CoberturaAceitaSoGrelha, 1m);
        Assert.True((await VerificarAsync(Provincia.Huila)).Cumpre);
        var depois = (await Como("Gestor").GetFromJsonAsync<ZonaCoberturaResponse>("/api/v1/cobertura/zonas/Huila", Json))!;
        Assert.True(depois.Vendavel);
        Assert.True(depois.Minimos.AceitaSoGrelha);
    }

    [Fact]
    public async Task EstacaoParcial_EForaDoRaio()
    {
        using (var s = _factory.Services.CreateScope())
            await CoberturaTeste.EstacaoComSerieAsync(s.ServiceProvider.GetRequiredService<AppDbContext>(), "T6-LONGE", Provincia.Huila, -13.7356, 15.0711, 12);
        var longe = await VerificarAsync(Provincia.Huila, -14.9177, 13.4925);
        Assert.Equal((EstadoCobertura.EstacaoParcial, CoberturaCalculator.EstacaoForaDoRaio), (longe.Estado, longe.Codigo));
        var perto = await VerificarAsync(Provincia.Huila, -13.74, 15.07);
        Assert.True(perto.Cumpre);
        var zona = (await Como("Gestor").GetFromJsonAsync<ZonaCoberturaResponse>("/api/v1/cobertura/zonas/Huila", Json))!;
        Assert.Equal(["calibracao_homologada"], zona.RecursosEmFalta!.Select(r => r.Codigo));
    }

    [Fact]
    public async Task AvisosDeZona_LimiteAnteriorELimitrofe_NaoBloqueiam()
    {
        await DefinirAsync(CodigosParametros.CoberturaAceitaSoGrelha, 1m);
        var luanda = await VerificarAsync(Provincia.Luanda);
        Assert.Contains(luanda.Avisos, a => a.StartsWith(CoberturaService.AvisoLimiteAnterior2024));
        var icolo = await VerificarAsync(Provincia.IcoloEBengo);
        Assert.Contains(icolo.Avisos, a => a.StartsWith(CoberturaService.AvisoZonaLimitrofe));
    }

    [Fact]
    public async Task Mapa_21Zonas_ComNEstacoes_EPerfis()
    {
        var mapa = await Como("Operador").GetStringAsync("/api/v1/cobertura/mapa");
        using var doc = JsonDocument.Parse(mapa);
        var features = doc.RootElement.GetProperty("features").EnumerateArray().ToList();
        Assert.Equal(21, features.Count);
        Assert.All(features, f =>
        {
            var p = f.GetProperty("properties");
            foreach (var campo in new[] { "codigo", "nome", "estado", "corToken", "nEstacoes", "limiteAnterior2024" })
                Assert.True(p.TryGetProperty(campo, out _), campo);
            Assert.Contains(p.GetProperty("corToken").GetString(), new[] { "sem_dados", "so_grelha", "parcial", "calibrada" });
        });
        Assert.False(string.IsNullOrEmpty(doc.RootElement.GetProperty("atribuicao").GetString()));
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Cliente").GetAsync("/api/v1/cobertura/mapa")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Inspector").GetAsync("/api/v1/cobertura/resumo")).StatusCode);
    }
}
