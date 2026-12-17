using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Models;
using CadeLabs.Application.Services;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.ValueObjects;
using CadeLabs.Infrastructure.Fontes;
using CadeLabs.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CadeLabs.Tests;

/// <summary>Fecho dos dados (D3): regras de qualidade com séries sintéticas de resposta conhecida, saúde e intervalo de Wilson.</summary>
public class QualidadeDadosCalculatorTests
{
    private static readonly RegrasQualidade Regras = new(300m, 30, 7, new HashSet<int> { 11, 12, 1, 2, 3 }, new DateOnly(2026, 6, 1));

    private static List<ObservacaoQualidade> Serie(DateOnly inicio, params decimal?[] valores) =>
        valores.Select((v, i) => new ObservacaoQualidade(Guid.NewGuid(), inicio.AddDays(i), v)).ToList();

    [Fact]
    public void Negativo_Rejeitada_AcimaDoMaximo_Suspeita_ValorNuncaMuda()
    {
        var s = Serie(new DateOnly(2025, 1, 1), 5m, -1m, 450m, 12m);
        var r = QualidadeDadosCalculator.Avaliar(s, Regras).ToDictionary(a => a.Id);
        Assert.Equal(EstadoQualidadeObservacao.Valida, r[s[0].Id].Estado);
        Assert.Equal(EstadoQualidadeObservacao.Rejeitada, r[s[1].Id].Estado);
        Assert.Contains("VALOR_NEGATIVO", r[s[1].Id].Motivo);
        Assert.Equal(EstadoQualidadeObservacao.Suspeita, r[s[2].Id].Estado);
        Assert.Contains("ACIMA_DO_MAXIMO_DIARIO", r[s[2].Id].Motivo);
        Assert.Equal(450m, s[2].Milimetros); // o valor nunca muda, só o estado
    }

    [Fact]
    public void TrintaZerosSeguidos_NaEpocaChuvosa_Suspeitos_NaSeca_Validos()
    {
        var chuvosa = Serie(new DateOnly(2025, 1, 1), Enumerable.Repeat<decimal?>(0m, 30).ToArray());
        Assert.All(QualidadeDadosCalculator.Avaliar(chuvosa, Regras), a =>
        {
            Assert.Equal(EstadoQualidadeObservacao.Suspeita, a.Estado);
            Assert.Contains("ZEROS_SEGUIDOS_EPOCA_CHUVOSA", a.Motivo);
        });
        var seca = Serie(new DateOnly(2025, 6, 1), Enumerable.Repeat<decimal?>(0m, 30).ToArray());
        Assert.All(QualidadeDadosCalculator.Avaliar(seca, Regras), a => Assert.Equal(EstadoQualidadeObservacao.Valida, a.Estado));
        var curta = Serie(new DateOnly(2025, 1, 1), Enumerable.Repeat<decimal?>(0m, 29).ToArray());
        Assert.All(QualidadeDadosCalculator.Avaliar(curta, Regras), a => Assert.Equal(EstadoQualidadeObservacao.Valida, a.Estado));
    }

    [Fact]
    public void SeteValoresIguaisSeguidos_Suspeitos_DataFutura_Rejeitada()
    {
        var rep = Serie(new DateOnly(2025, 2, 1), 4.2m, 4.2m, 4.2m, 4.2m, 4.2m, 4.2m, 4.2m, 1m);
        var r = QualidadeDadosCalculator.Avaliar(rep, Regras);
        Assert.Equal(7, r.Count(a => a.Estado == EstadoQualidadeObservacao.Suspeita && a.Motivo!.Contains("VALOR_REPETIDO")));
        var futura = Serie(new DateOnly(2026, 6, 2), 3m);
        Assert.Equal(EstadoQualidadeObservacao.Rejeitada, QualidadeDadosCalculator.Avaliar(futura, Regras).Single().Estado);
    }

    [Theory]
    [InlineData(30, 30, 0, SaudeDados.Saudavel)]
    [InlineData(27, 30, 0, SaudeDados.Degradada)]   // 90 % < 95 %
    [InlineData(20, 30, 0, SaudeDados.Critica)]     // 66,7 % < 80 %
    [InlineData(30, 30, 7, SaudeDados.Degradada)]   // 7 dias sem dados > 5
    [InlineData(30, 30, 12, SaudeDados.Critica)]    // 12 > 10
    public void Saude_PorCompletudeEFrescura(int comValor, int janela, int diasDesdeUltima, SaudeDados esperado)
    {
        var hoje = new DateOnly(2026, 6, 1);
        var s = QualidadeDadosCalculator.Saude(comValor, janela, hoje.AddDays(-diasDesdeUltima), hoje, new LimiaresSaude(95m, 80m, 5, 10));
        Assert.Equal(esperado, s.Estado);
    }

    [Fact]
    public void Wilson_DoisEmVinte_IntervaloConhecido()
    {
        var (min, max) = QualidadeDadosCalculator.Wilson(2, 20);
        Assert.InRange(min, 2.7m, 2.9m);     // Wilson 95 %: 2,79 % – 30,10 %
        Assert.InRange(max, 30.0m, 30.2m);
    }
}

/// <summary>Fecho dos dados (D7): ERA5 pela Open-Meteo com HttpMessageHandler falso (nunca usa a rede).</summary>
public class Era5OpenMeteoAdapterTests
{
    private sealed class HandlerFalso(params (HttpStatusCode Codigo, string Corpo)[] respostas) : HttpMessageHandler
    {
        public List<Uri> Pedidos { get; } = [];
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Pedidos.Add(request.RequestUri!);
            var (c, corpo) = respostas[Math.Min(Pedidos.Count - 1, respostas.Length - 1)];
            return Task.FromResult(new HttpResponseMessage(c) { Content = new StringContent(corpo) });
        }
    }

    private const string Resposta = """
        {"latitude":-15.0,"longitude":13.5,"daily_units":{"time":"iso8601","precipitation_sum":"mm"},
         "daily":{"time":["2025-01-01","2025-01-02","2025-01-03"],"precipitation_sum":[8.10,2.20,null]}}
        """;

    private static readonly LocalObservacao Local = new()
        { Tipo = TipoLocalObservacao.Estacao, Codigo = "ERA5-TESTE-" + Guid.NewGuid().ToString("N")[..6], Latitude = -14.92, Longitude = 13.49 };

    private static OpcoesFontesExternas Opcoes => new() { Tentativas = 3, TimeoutSegundos = 5, CacheMinutos = 0 };

    [Fact]
    public async Task LeOsDias_EmMm_ComoReal_SoNoHostPermitido()
    {
        var h = new HandlerFalso((HttpStatusCode.OK, Resposta));
        var a = new Era5OpenMeteoAdapter(new HttpClient(h), Opcoes);
        var r = await a.LerAsync(new PedidoLeitura(new FonteDados { Codigo = "ERA5" }, null, Local, new DateOnly(2025, 1, 1), new DateOnly(2025, 1, 3)), default);
        Assert.Equal(3, r.Documentos.Count);
        Assert.Equal("archive-api.open-meteo.com", h.Pedidos.Single().Host);
        Assert.Contains("models=era5", h.Pedidos.Single().Query);
        Assert.Equal(8.10m, r.Documentos[0].Documento["milimetros"]!.GetValue<decimal>());
        Assert.Equal("real", r.Documentos[0].Documento["origemDados"]!.GetValue<string>());
        Assert.Equal("EmFalta", r.Documentos[2].Documento["qualidade"]!.GetValue<string>());
        // O documento cumpre o contrato observacao_v1.
        var contrato = new CadeLabs.Application.Contratos.ContratoObservacaoV1();
        Assert.All(r.Documentos, d => Assert.Empty(contrato.Converter(d).Erros));
    }

    [Fact]
    public async Task Erro500_TentaDeNovoComEspera_EDepoisLe()
    {
        Era5OpenMeteoAdapter.LimparCache();
        var h = new HandlerFalso((HttpStatusCode.InternalServerError, "{}"), (HttpStatusCode.OK, Resposta));
        var a = new Era5OpenMeteoAdapter(new HttpClient(h), Opcoes);
        var r = await a.LerAsync(new PedidoLeitura(null, null, Local, new DateOnly(2025, 1, 1), new DateOnly(2025, 1, 3)), default);
        Assert.Equal(2, h.Pedidos.Count);
        Assert.Equal(3, r.Documentos.Count);
    }

    [Fact]
    public async Task SempreEmErro_FonteExternaIndisponivel_SemExcederAsTentativas()
    {
        var h = new HandlerFalso((HttpStatusCode.ServiceUnavailable, "{}"));
        var a = new Era5OpenMeteoAdapter(new HttpClient(h), new OpcoesFontesExternas { Tentativas = 2, TimeoutSegundos = 5, CacheMinutos = 0 });
        var local = new LocalObservacao { Codigo = "ERA5-ERRO", Latitude = -12, Longitude = 15 };
        var e = await Assert.ThrowsAsync<ValidacaoException>(() =>
            a.LerAsync(new PedidoLeitura(null, null, local, new DateOnly(2025, 1, 1), new DateOnly(2025, 1, 2)), default));
        Assert.Equal("FONTE_EXTERNA_INDISPONIVEL", e.Codigo);
        Assert.Equal(2, h.Pedidos.Count);
    }

    [Fact]
    public async Task PeriodoLongoDemais_Recusado_SemPedido()
    {
        var h = new HandlerFalso((HttpStatusCode.OK, Resposta));
        var a = new Era5OpenMeteoAdapter(new HttpClient(h), Opcoes);
        await Assert.ThrowsAsync<ValidacaoException>(() =>
            a.LerAsync(new PedidoLeitura(null, null, Local, new DateOnly(2020, 1, 1), new DateOnly(2025, 1, 1)), default));
        Assert.Empty(h.Pedidos);
        Assert.Equal(["archive-api.open-meteo.com"], Era5OpenMeteoAdapter.HostsPermitidos);
    }
}

/// <summary>Fecho dos dados (D3, D8): endpoints de qualidade, INAMET com idExterno e temperatura, e GGPEN (NDVI, áreas agrícolas).</summary>
public class FechoDadosEndpointTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions Json = FechoUtilizadoresCarteiraTests.Json;
    private readonly ApiFactory _factory = new();

    public async Task InitializeAsync() => await _factory.SemearAsync();
    public async Task DisposeAsync() => await _factory.DisposeAsync();

    private HttpClient Como(string? perfil)
    {
        var http = _factory.CreateClient();
        if (perfil is null) return http;
        http.DefaultRequestHeaders.Add("X-Demo-Perfil", perfil);
        if (perfil == "Cliente") http.DefaultRequestHeaders.Add("X-Demo-AgricultorId", Guid.NewGuid().ToString());
        return http;
    }

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("Cliente", HttpStatusCode.Forbidden)]
    [InlineData("Inspector", HttpStatusCode.Forbidden)]
    [InlineData("Gestor", HttpStatusCode.OK)]
    [InlineData("Operador", HttpStatusCode.OK)]
    public async Task QualidadeResumo_PorPerfil(string? perfil, HttpStatusCode esperado) =>
        Assert.Equal(esperado, (await Como(perfil).GetAsync("/api/v1/qualidade/resumo")).StatusCode);

    [Fact]
    public async Task ResolverConflito_SoGestor_EAlheioDa404()
    {
        var corpo = new { escolha = "gravado", motivo = "Confirmado com o INAMET." };
        Assert.Equal(HttpStatusCode.Unauthorized, (await Como(null).PostAsJsonAsync($"/api/v1/qualidade/conflitos/{Guid.NewGuid()}/resolver", corpo)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Operador").PostAsJsonAsync($"/api/v1/qualidade/conflitos/{Guid.NewGuid()}/resolver", corpo)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Como("Gestor").PostAsJsonAsync($"/api/v1/qualidade/conflitos/{Guid.NewGuid()}/resolver", corpo)).StatusCode);
    }

    [Fact]
    public async Task ConflitoEntrePacotes_FicaEmQuarentena_GestorResolve_ValorNovoEntra_ComAuditoria()
    {
        using var scope = _factory.Services.CreateScope();
        var obs = scope.ServiceProvider.GetRequiredService<IObservacaoService>();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var codigo = "QUAR-" + Guid.NewGuid().ToString("N")[..6];
        ObservacaoContrato Uma(decimal mm) => new("observacao_v1", "CHIRPS", "v-quarentena", new LocalContrato(TipoLocalObservacao.Estacao, codigo, -14.9, 13.5, null),
            new DateTime(2025, 1, 10, 0, 0, 0, DateTimeKind.Utc), new DateTime(2025, 1, 11, 0, 0, 0, DateTimeKind.Utc), Granularidade.Diaria, mm,
            QualidadeObservacao.Preliminar, ContratoV1Teste.Hash, "teste");
        var opcoes = new OpcoesIngestao { ConflitosEmQuarentena = true };
        Assert.Equal(1, (await obs.IngerirAsync([Uma(12m)], new string('1', 64), default, opcoes)).Gravadas);
        var r = await obs.IngerirAsync([Uma(12m)], new string('2', 64), default, opcoes);
        Assert.Equal((0, 0), (r.Gravadas, r.EmQuarentena));                // mesmo valor: ignorado
        r = await obs.IngerirAsync([Uma(15m)], new string('3', 64), default, opcoes);
        Assert.Equal((0, 1), (r.Gravadas, r.EmQuarentena));                // valor diferente: quarentena

        var conflitos = (await Como("Operador").GetFromJsonAsync<List<ConflitoObservacaoResponse>>("/api/v1/qualidade/conflitos?estado=Pendente", Json))!;
        var c = Assert.Single(conflitos, x => x.MilimetrosNovo == 15m);
        Assert.Equal(12m, c.MilimetrosGravado);
        var resp = await Como("Gestor").PostAsJsonAsync($"/api/v1/qualidade/conflitos/{c.Id}/resolver", new { escolha = "novo", motivo = "Correcção confirmada pelo INAMET." });
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,
            (await Como("Gestor").PostAsJsonAsync($"/api/v1/qualidade/conflitos/{c.Id}/resolver", new { escolha = "novo", motivo = "outra vez" })).StatusCode);

        var localId = await db.LocaisObservacao.AsNoTracking().Where(l => l.Codigo == codigo).Select(l => l.Id).SingleAsync();
        var valores = await db.ObservacoesPrecipitacao.AsNoTracking().Where(o => o.LocalObservacaoId == localId).ToListAsync();
        Assert.Contains(valores, o => o.Milimetros == 12m && o.EstadoQualidade == EstadoQualidadeObservacao.Rejeitada && o.MotivoQualidade!.StartsWith("GESTOR"));
        Assert.Contains(valores, o => o.Milimetros == 15m && o.EstadoQualidade == EstadoQualidadeObservacao.Valida);
        Assert.True(await db.RegistosAuditoria.AnyAsync(a => a.Accao == CadeLabs.Application.Auditoria.AccoesAuditoria.ResolverConflitoObservacao));
    }

    [Fact]
    public async Task Inamet_IdExterno_DuplicadoNaoMuda_OutroValor409_TemperaturaGuardada_Atraso()
    {
        var http = Como("Operador");
        var dia = new DateOnly(2026, 1, 10);
        object Corpo(decimal mm, decimal? tmin = 18m) => new
        {
            fonteTipo = "CHIRPS_GRADE", fonteId = "-14.925,13.475", data = dia, milimetros = mm, idExterno = "INAMET-LUB-20260110",
            observadoEm = new DateTime(2026, 1, 10, 18, 0, 0, DateTimeKind.Utc), temperaturaMinimaC = tmin, temperaturaMaximaC = 29m
        };
        var r1 = await http.PostAsJsonAsync("/api/v1/eventos/inamet/chuva", Corpo(7m));
        Assert.Equal(HttpStatusCode.OK, r1.StatusCode);
        var i1 = (await r1.Content.ReadFromJsonAsync<IngestaoResponse>(Json))!;
        Assert.True(i1.TemperaturaGuardada);
        Assert.NotNull(i1.AtrasoHoras);
        var i2 = (await (await http.PostAsJsonAsync("/api/v1/eventos/inamet/chuva", Corpo(7m))).Content.ReadFromJsonAsync<IngestaoResponse>(Json))!;
        Assert.True(i2.Duplicado);
        Assert.Equal(HttpStatusCode.Conflict, (await http.PostAsJsonAsync("/api/v1/eventos/inamet/chuva", Corpo(9m))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await http.PostAsJsonAsync("/api/v1/eventos/inamet/chuva", Corpo(7m, tmin: 90m))).StatusCode);
        var temps = await http.GetFromJsonAsync<List<TemperaturaResponse>>($"/api/v1/eventos/inamet/temperaturas/{i1.EstacaoId}?de=2026-01-01&ate=2026-01-31", Json);
        Assert.Equal(18m, Assert.Single(temps!).MinimaC);
    }

    [Fact]
    public async Task Ggpen_Ndvi_Idempotente_ValorInvalidoRecusado_SoCarregadoresDeDados()
    {
        var corpo = new
        {
            itens = new object[]
            {
                new { idExterno = "NDVI-HUILA-2026-01-10", indice = "NDVI", data = "2026-01-10", valor = 0.42m, resolucaoMetros = 250, provincia = "Huila" },
                new { idExterno = "NDVI-MAU", indice = "NDVI", data = "2026-01-10", valor = 1.7m, resolucaoMetros = 250, provincia = "Huila" }
            }
        };
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Cliente").PostAsJsonAsync("/api/v1/fontes/ggpen/indices", corpo)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Como(null).PostAsJsonAsync("/api/v1/fontes/ggpen/indices", corpo)).StatusCode);
        var r = (await (await Como("Operador").PostAsJsonAsync("/api/v1/fontes/ggpen/indices", corpo)).Content.ReadFromJsonAsync<RecepcaoGgpenResponse>(Json))!;
        Assert.Equal((2, 1, 0), (r.Recebidos, r.Novos, r.JaExistentes));
        Assert.Contains(r.Erros, e => e.Contains("VALOR_FORA_DO_INTERVALO"));
        r = (await (await Como("Operador").PostAsJsonAsync("/api/v1/fontes/ggpen/indices", corpo)).Content.ReadFromJsonAsync<RecepcaoGgpenResponse>(Json))!;
        Assert.Equal((0, 1), (r.Novos, r.JaExistentes));
        var lista = await Como("Gestor").GetFromJsonAsync<List<IndiceVegetacaoResponse>>("/api/v1/fontes/ggpen/indices?provincia=Huila", Json);
        Assert.Contains("Não activa nem bloqueia", Assert.Single(lista!).Nota);
    }

    [Fact]
    public async Task Ggpen_AreaAgricola_ParcelaFora_SoAviso()
    {
        var corpo = new { itens = new[] { new { idExterno = "AREA-LUB-1", nome = "Vale do Lubango", provincia = "Huila", usoSolo = "Cultivo de sequeiro",
            latitudeMin = -15.0, latitudeMax = -14.8, longitudeMin = 13.4, longitudeMax = 13.6 } } };
        Assert.Equal(1, (await (await Como("Gestor").PostAsJsonAsync("/api/v1/fontes/ggpen/areas-agricolas", corpo)).Content
            .ReadFromJsonAsync<RecepcaoGgpenResponse>(Json))!.Novos);
        using var scope = _factory.Services.CreateScope();
        var geo = scope.ServiceProvider.GetRequiredService<IGeoespacialService>();
        Localizacao Em(double lat, double lon) => new() { Provincia = Provincia.Huila, Municipio = "Lubango", Latitude = lat, Longitude = lon, Origem = OrigemCoordenadas.Gps };
        Assert.Null(await geo.AvisoAreaAgricolaAsync(Em(-14.9, 13.5), default));
        Assert.StartsWith("PARCELA_FORA_DE_AREA_AGRICOLA", await geo.AvisoAreaAgricolaAsync(Em(-14.2, 14.5), default));
        Assert.Null(await geo.AvisoAreaAgricolaAsync(new Localizacao { Provincia = Provincia.Huambo, Municipio = "Huambo", Latitude = -12.7, Longitude = 15.7, Origem = OrigemCoordenadas.Gps }, default));
    }

    [Fact]
    public async Task Lacunas_PorPerfil_E404Alheio()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await Como(null).GetAsync($"/api/v1/estacoes/{Guid.NewGuid()}/lacunas")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Cliente").GetAsync($"/api/v1/estacoes/{Guid.NewGuid()}/lacunas")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Como("Gestor").GetAsync($"/api/v1/estacoes/{Guid.NewGuid()}/lacunas")).StatusCode);
    }

    [Fact]
    public async Task Chirps_Importar_PeloPipeline_SoLinhasCHIRPS_EPedeAQualidade()
    {
        var csv = ContratoV1Teste.Csv(
            ContratoV1Teste.Linha("CHIRPS_PENTADAS", "CHIRPS-PEN-1", "2025-01-01", "2025-01-05", "12.5", "v3.0-final", lat: -14.9, lon: 13.5),
            ContratoV1Teste.Linha("CHIRPS_PENTADAS", "CHIRPS-PEN-1", "2025-01-06", "2025-01-10", "", "v3.0-final", lat: -14.9, lon: 13.5));
        HttpContent Corpo() => new MultipartFormDataContent { { new ByteArrayContent(csv), "ficheiro", "observacao_v1_CHIRPS.csv" } };
        Assert.Equal(HttpStatusCode.Unauthorized, (await Como(null).PostAsync("/api/v1/fontes/chirps/importar", Corpo())).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Inspector").PostAsync("/api/v1/fontes/chirps/importar", Corpo())).StatusCode);
        var r = await Como("Operador").PostAsync("/api/v1/fontes/chirps/importar", Corpo());
        Assert.True(r.StatusCode == HttpStatusCode.OK, await r.Content.ReadAsStringAsync());
        var i = (await r.Content.ReadFromJsonAsync<IngestaoObservacoesResponse>(Json))!;
        Assert.Equal((2, 2, 1), (i.Lidas, i.Gravadas, i.EmFalta));
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.True(await db.Trabalhos.AnyAsync(t => t.Tipo == TipoTrabalho.AvaliarQualidade));          // pipeline único
        Assert.True(await db.RegistosAuditoria.AnyAsync(a => a.Accao == CadeLabs.Application.Auditoria.AccoesAuditoria.ImportarChirps));

        var outra = ContratoV1Teste.Csv(ContratoV1Teste.Linha("ERA5LAND", "CHIRPS-PEN-1", "2025-01-11", "2025-01-15", "3", "v1", lat: -14.9, lon: 13.5));
        Assert.Equal(HttpStatusCode.BadRequest, (await Como("Operador").PostAsync("/api/v1/fontes/chirps/importar",
            new MultipartFormDataContent { { new ByteArrayContent(outra), "ficheiro", "outra.csv" } })).StatusCode);
    }

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("Cliente", HttpStatusCode.Forbidden)]
    [InlineData("Gestor", HttpStatusCode.OK)]
    [InlineData("Operador", HttpStatusCode.OK)]
    public async Task DadosEstado_PorPerfil_ComPipelineEFontes(string? perfil, HttpStatusCode esperado)
    {
        var r = await Como(perfil).GetAsync("/api/v1/dados/estado");
        Assert.Equal(esperado, r.StatusCode);
        if (esperado != HttpStatusCode.OK) return;
        var e = (await r.Content.ReadFromJsonAsync<DadosEstadoResponse>(Json))!;
        Assert.Equal(8, e.Pipeline.Count);
        Assert.Contains(e.Fontes, f => f.Codigo == "ERA5" && f.EstadoCalibracao == "NuncaCalibrada");
    }

    [Fact]
    public async Task FontesDoModeloNossa_Semeadas_SemMudarAsExistentes()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var f = await db.FontesDados.AsNoTracking().ToDictionaryAsync(x => x.Codigo);
        Assert.Equal(PapelFonte.Confirmacao, f["GGPEN"].Papel);
        Assert.Equal((PapelFonte.Contingencia, "Era5OpenMeteo"), (f["ERA5"].Papel, f["ERA5"].TipoAdapter));
        Assert.False(f["NASA_POWER"].Activa);
        Assert.Equal(PapelFonte.Principal, f["INAMET"].Papel);
        Assert.Contains("Copernicus", f["ERA5"].Licenca);
    }
}
