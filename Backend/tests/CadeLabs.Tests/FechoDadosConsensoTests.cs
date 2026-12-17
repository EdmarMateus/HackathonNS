using System.Reflection;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Services;
using CadeLabs.Application.Volume;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;
using CadeLabs.Infrastructure.Persistence.Seed;
using Microsoft.Extensions.DependencyInjection;

namespace CadeLabs.Tests;

/// <summary>Falso mínimo por DispatchProxy: só os métodos que o teste responde; os outros falham alto.</summary>
public class Falso<T> : DispatchProxy where T : class
{
    private Func<string, object?[], object?>? _responder;
    public static T Criar(Func<string, object?[], object?> responder)
    {
        var p = Create<T, Falso<T>>();
        ((Falso<T>)(object)p)._responder = responder;
        return p;
    }
    protected override object? Invoke(MethodInfo? metodo, object?[]? args) =>
        _responder!(metodo!.Name, args ?? []) ?? throw new NotSupportedException($"{typeof(T).Name}.{metodo.Name} não é usado neste teste.");
}

/// <summary>
/// Fecho dos dados (D3, D6, D8): modelo nacional combinado (INAMET decide, GGPEN por satélite confirma), fonte crítica → Suspenso,
/// dados simulados → nunca Concordante.
/// </summary>
public class FechoDadosConsensoTests
{
    private static readonly DateOnly Inicio = new(2027, 1, 1), Fim = new(2027, 1, 10);

    private sealed class VolumeComPentadas : IRepositorioVolume
    {
        public List<AcumuladoPentada> Acumulados { get; } = [];
        public List<ClimatologiaPentada> Climas { get; } = [];
        public Task<IReadOnlyList<AcumuladoPentada>> AcumuladosAsync(Guid localId, Guid fonteId, int a, int b, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<AcumuladoPentada>>(Acumulados.Where(x => x.LocalObservacaoId == localId && x.FonteDadosId == fonteId).ToList());
        public Task<IReadOnlyList<ClimatologiaPentada>> ClimatologiaAsync(Guid localId, Guid? fonteId, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<ClimatologiaPentada>>(Climas.Where(x => x.LocalObservacaoId == localId && x.FonteDadosId == fonteId).ToList());
        public Task<IReadOnlyList<(Guid LocalId, Guid FonteId)>> ParesComObservacoesAsync(Guid? f, Guid? l, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<ObservacaoLeve>> ObservacoesAsync(Guid l, Guid f, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyDictionary<Guid, EstadoVersao>> EstadosVersoesAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct) => throw new NotSupportedException();
        public Task SubstituirAcumuladosAsync(Guid l, Guid f, IReadOnlyList<AcumuladoPentada> linhas, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<(Guid LocalId, Guid FonteId)>> ParesComAcumuladosAsync(Guid? f, Guid? l, CancellationToken ct) => throw new NotSupportedException();
        public Task SubstituirClimatologiaAsync(Guid l, Guid f, int a, int b, IReadOnlyList<ClimatologiaPentada> linhas, CancellationToken ct) => throw new NotSupportedException();
    }

    /// <param name="ggpen">mm do satélite por pêntada (nulo = em falta); sem array, o GGPEN não está atribuído.</param>
    private static ChuvaJanelaService Leitor(decimal?[]? ggpen, SaudeDados saudeInamet = SaudeDados.Saudavel, int simuladas = 0,
        DateOnly? hoje = null)
    {
        var dados = new FontesObservacoesFalsos();
        dados.Parametros.AddRange(ParametrosActuariaisSeed.Catalogo);
        var inamet = new FonteDados { Codigo = "INAMET", Tipo = TipoFonteDados.Estacao };
        var sat = new FonteDados { Codigo = "GGPEN", Tipo = TipoFonteDados.Grelha };
        dados.Fontes.AddRange([inamet, sat]);
        var local = new LocalObservacao { Codigo = "INAMET-LUBANGO", Provincia = Provincia.Huila };
        var v = new VolumeComPentadas();
        foreach (var (i, ini, mm) in new[] { (1, Inicio, 5m), (2, Inicio.AddDays(5), 7m) })
        {
            v.Acumulados.Add(new AcumuladoPentada { LocalObservacaoId = local.Id, FonteDadosId = inamet.Id, Inicio = ini, Fim = ini.AddDays(4),
                PentadaDoAno = i, Milimetros = mm, CompletudePct = 100m });
            v.Climas.Add(new ClimatologiaPentada { LocalObservacaoId = local.Id, FonteDadosId = inamet.Id, PentadaDoAno = i, AnoInicio = 1991,
                AnoFim = 2020, PercentisJson = "{\"10\": 1.0, \"50\": 20}" });
        }
        var pentadas = new[] { (Inicio, 5m, 0), (Inicio.AddDays(5), 7m, 1) }.Select(x => new PentadaConsensoResponse(x.Item1, x.Item1.AddDays(4), x.Item2,
            new ValorFonteConsensoResponse("INAMET", PapelFonte.Principal, x.Item2, false, 0m),
            ggpen is null ? [] : [new ValorFonteConsensoResponse("GGPEN", PapelFonte.Confirmacao, ggpen[x.Item3], false, ggpen[x.Item3] - x.Item2)], "")).ToList();
        var consenso = Falso<IConsensoService>.Criar((_, _) =>
            Task.FromResult(new ConsensoResponse(Provincia.Huila, local.Codigo, Inicio, Fim, pentadas)));
        var fonteChuva = Falso<IFonteChuvaService>.Criar((m, _) => m == nameof(IFonteChuvaService.LocalDeObservacaoAsync)
            ? Task.FromResult<LocalObservacao?>(local) : null);
        var qualidade = Falso<IQualidadeDadosService>.Criar((m, a) => m == nameof(IQualidadeDadosService.SaudeLocalAsync)
            ? Task.FromResult<SaudeLocalResponse?>(new SaudeLocalResponse(local.Id, local.Codigo, "INAMET", false, saudeInamet, saudeInamet.ToString(),
                saudeInamet == SaudeDados.Critica ? 40m : 100m, saudeInamet == SaudeDados.Critica ? 15 : 0, 0, 0,
                saudeInamet == SaudeDados.Critica ? ["COMPLETUDE_CRITICA"] : []))
            : null);
        var repo = Falso<IDadosQualidadeRepository>.Criar((m, _) => m == nameof(IDadosQualidadeRepository.ContarSimuladasAsync) ? Task.FromResult(simuladas) : null);
        return new ChuvaJanelaService(fonteChuva, new EstacaoRepositorioFalso(), consenso, v, dados, dados,
            new RelogioFixo(hoje ?? new DateOnly(2027, 1, 20)), qualidade, repo);
    }

    private static readonly Apolice Apolice = new() { EstacaoId = Guid.NewGuid() };

    [Fact]
    public async Task InametEGgpenDeAcordo_Concordante_ComEvidenciaDasDuas()
    {
        var r = await Leitor([6m, 8m]).LerAsync(Apolice, Inicio, Fim, default);
        Assert.Equal(EstadoConsensoJanela.Concordante, r.Consenso);
        Assert.Equal(12m, r.ChuvaMm);
        Assert.Equal(14m, r.ConfirmacaoMm);
        Assert.Contains(r.Evidencia, e => e.StartsWith("Modelo combinado"));
        Assert.Null(r.MotivoSuspensao);
    }

    [Fact]
    public async Task SemGgpenNumaPentada_Preliminar_SemConfirmacaoSatelite()
    {
        var r = await Leitor([6m, null]).LerAsync(Apolice, Inicio, Fim, default);
        Assert.Equal(EstadoConsensoJanela.Preliminar, r.Consenso);
        Assert.Contains(r.Evidencia, e => e.StartsWith(ChuvaJanelaService.SemConfirmacaoSatelite));
    }

    [Fact]
    public async Task GgpenNaoAtribuido_ComportamentoAnterior_Concordante()
    {
        var r = await Leitor(null).LerAsync(Apolice, Inicio, Fim, default);
        Assert.Equal(EstadoConsensoJanela.Concordante, r.Consenso);
        Assert.DoesNotContain(r.Evidencia, e => e.Contains(ChuvaJanelaService.SemConfirmacaoSatelite));
    }

    [Fact]
    public async Task InametCritico_JanelaRecente_Suspenso_ComMotivo()
    {
        var r = await Leitor([6m, 8m], SaudeDados.Critica).LerAsync(Apolice, Inicio, Fim, default);
        Assert.StartsWith(ChuvaJanelaService.FonteCritica, r.MotivoSuspensao);
        Assert.Contains("COMPLETUDE_CRITICA", r.MotivoSuspensao);
    }

    [Fact]
    public async Task InametCritico_JanelaAntiga_NaoSuspende()
    {
        var r = await Leitor([6m, 8m], SaudeDados.Critica, hoje: new DateOnly(2027, 6, 1)).LerAsync(Apolice, Inicio, Fim, default);
        Assert.Null(r.MotivoSuspensao);
    }

    [Fact]
    public async Task ValoresSimulados_NuncaConcordante()
    {
        var r = await Leitor([6m, 8m], simuladas: 2).LerAsync(Apolice, Inicio, Fim, default);
        Assert.Equal(EstadoConsensoJanela.Preliminar, r.Consenso);
        Assert.Contains(r.Evidencia, e => e.StartsWith(ChuvaJanelaService.DadosSimulados));
    }
}

/// <summary>Fecho dos dados (D7): o ERA5 (contingência) só decide quando as fontes nacionais faltam, e então no máximo Preliminar.</summary>
public class FechoDadosContingenciaEndpointTests : IAsyncLifetime
{
    private static readonly System.Text.Json.JsonSerializerOptions Json = FechoUtilizadoresCarteiraTests.Json;
    private readonly ApiFactory _factory = new();

    public async Task InitializeAsync()
    {
        await _factory.SemearAsync();
        await CoberturaTeste.EstacaoHuilaAsync(_factory);
    }
    public async Task DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task EventosGerar_SoComEra5_Preliminar_NuncaAprovadoAutomatico()
    {
        var http = _factory.CreateClient();
        http.DefaultRequestHeaders.Add("X-Demo-Perfil", "Gestor");
        var r = await System.Net.Http.Json.HttpClientJsonExtensions.PostAsJsonAsync(http, "/api/v1/demo/fluxo/ExcessoChuva", new { });
        var fluxo = System.Text.Json.JsonSerializer.Deserialize<DemoFluxoResponse>(await r.Content.ReadAsStringAsync(), Json)!;

        using (var s = _factory.Services.CreateScope())
        {
            var sp = s.ServiceProvider;
            var db = sp.GetRequiredService<CadeLabs.Infrastructure.Persistence.AppDbContext>();
            var apolice = await db.Apolices.FindAsync(fluxo.Apolice.Id);
            var local = (await sp.GetRequiredService<IFonteChuvaService>().LocalDeObservacaoAsync(apolice!.EstacaoId!.Value, default))!;
            var era5 = db.FontesDados.Single(f => f.Codigo == "ERA5");
            for (var n = 1; n <= 6; n++)
            {
                var ini = new DateOnly(2026, 11, 5 * (n - 1) + 1);
                db.AcumuladosPentada.Add(new AcumuladoPentada { LocalObservacaoId = local.Id, FonteDadosId = era5.Id, Inicio = ini,
                    Fim = n == 6 ? new DateOnly(2026, 11, 30) : ini.AddDays(4), PentadaDoAno = 60 + n, Milimetros = 2m, DiasComDado = 5, DiasEsperados = 5,
                    CompletudePct = 100m });
                db.ClimatologiasPentada.Add(new ClimatologiaPentada { LocalObservacaoId = local.Id, FonteDadosId = era5.Id, PentadaDoAno = 60 + n,
                    AnoInicio = 1991, AnoFim = 2020, PercentisJson = "{\"10\": 5, \"50\": 30}" });
            }
            await db.SaveChangesAsync();
            // O consenso lê as observações diárias: 30 dias do ERA5 (0,4 mm/dia) pelo pipeline de ingestão.
            var lote = Enumerable.Range(0, 30).Select(d => new CadeLabs.Application.Models.ObservacaoContrato("observacao_v1", "ERA5", "era5-openmeteo",
                new CadeLabs.Application.Models.LocalContrato(local.Tipo, local.Codigo, local.Latitude, local.Longitude, local.Altitude),
                new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc).AddDays(d), new DateTime(2026, 11, 2, 0, 0, 0, DateTimeKind.Utc).AddDays(d),
                Granularidade.Diaria, 0.4m, QualidadeObservacao.Preliminar, ContratoV1Teste.Hash, "teste")).ToList();
            Assert.Equal(30, (await sp.GetRequiredService<IObservacaoService>().IngerirAsync(lote, new string('e', 64), default)).Gravadas);
        }
        var g = await System.Net.Http.Json.HttpClientJsonExtensions.PostAsJsonAsync(http, "/api/v1/eventos/gerar",
            new { apoliceId = fluxo.Apolice.Id, janelaInicio = "2026-11-01", janelaFim = "2026-11-30" });
        var corpo = await g.Content.ReadAsStringAsync();
        Assert.True(g.IsSuccessStatusCode, corpo);
        Assert.Contains("ERA5", corpo);
        Assert.Contains("Preliminar", corpo);
        Assert.DoesNotContain("\"estado\":\"Pago\"", corpo);
        Assert.DoesNotContain("\"estado\":\"Aprovado\"", corpo);
    }
}
