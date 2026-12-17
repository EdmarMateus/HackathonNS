using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Trabalhos;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Regras;
using CadeLabs.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CadeLabs.Tests;

/// <summary>Fecho dos dados (D9): backtest e métricas de calibração com séries sintéticas de resposta conhecida.</summary>
public class BacktestCalculatorTests
{
    private static readonly NivelSeveridade[] Niveis = [new(1, 70m, 25m, 30m), new(2, 50m, 50m, 15m), new(3, 30m, 100m, 5m)];

    [Fact]
    public void DoisEmVinteAnosNoNivel3_Frequencia10_PerdaEmpirica10_Assumida20()
    {
        var anos = Enumerable.Range(2001, 20).Select(a => new AnoBacktest(a, a is 2005 or 2015 ? 10m : 40m, 40m)).ToList();
        var r = BacktestCalculator.Calcular(anos, Niveis, 40m, 10);
        var n3 = r.Niveis.Single(n => n.Nivel == 3);
        Assert.Equal((2, 10m), (n3.Anos, n3.FrequenciaPct));
        Assert.InRange(n3.IcMinPct, 2.7m, 2.9m);
        Assert.InRange(n3.IcMaxPct, 30.0m, 30.2m);
        Assert.Equal(10m, r.PerdaEmpiricaPct);       // 2/20 × 100 %
        Assert.Equal(20m, r.PerdaAssumidaPct);       // 30 %×25 % + 15 %×50 % + 5 %×100 %
        Assert.Equal(28m, r.PremioPct);              // 20 × 1,40
        Assert.Equal(0.3571m, r.LossRatio);
        Assert.Empty(r.Avisos);
    }

    [Fact]
    public void NivelEOMaisSevero_AnoSemDadosFicaDeFora_AmostraPequena()
    {
        var anos = new[] { new AnoBacktest(2020, 28m, 40m), new AnoBacktest(2021, 20m, 40m), new AnoBacktest(2022, null, null), new AnoBacktest(2023, 40m, 40m) };
        var r = BacktestCalculator.Calcular(anos, Niveis, 40m, 10);
        Assert.Equal([1, 2, null, null], r.PorAno.Select(a => a.Nivel));   // 70 % → nível 1; 50 % → nível 2
        Assert.Equal(3, r.AnosComDados);
        Assert.Contains(r.Avisos, a => a.StartsWith(BacktestCalculator.AmostraPequena));
    }

    [Fact]
    public void Metricas_ViesRmseCorrelacaoEConcordancia()
    {
        var pares = new List<(decimal, decimal)> { (12m, 10m), (2m, 4m), (22m, 20m), (3m, 1m) };
        var m = BacktestCalculator.Metricas(pares, 5m);
        Assert.Equal((4, 1m, 2m), (m.Pares, m.ViesMm, m.RmseMm));   // diferenças 2, −2, 2, 2
        Assert.Equal(100m, m.ConcordanciaPct);
        Assert.Equal(100m, m.DeteccaoPct);
        Assert.True(m.Correlacao > 0.98);
    }
}

public class FechoDadosBacktestEndpointTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions Json = FechoUtilizadoresCarteiraTests.Json;
    private readonly ApiFactory _factory = new();
    public async Task InitializeAsync() => await _factory.SemearAsync();
    public async Task DisposeAsync() => await _factory.DisposeAsync();

    private HttpClient Como(string? perfil)
    {
        var http = _factory.CreateClient();
        if (perfil is not null) http.DefaultRequestHeaders.Add("X-Demo-Perfil", perfil);
        if (perfil == "Cliente") http.DefaultRequestHeaders.Add("X-Demo-AgricultorId", Guid.NewGuid().ToString());
        return http;
    }

    private async Task<(Guid Local, Guid Fonte)> SerieSinteticaAsync()
    {
        using var s = _factory.Services.CreateScope();
        var db = s.ServiceProvider.GetRequiredService<AppDbContext>();
        var fonte = await db.FontesDados.SingleAsync(f => f.Codigo == "CHIRPS");
        var local = new LocalObservacao { Codigo = "BT-" + Guid.NewGuid().ToString("N")[..6], Tipo = TipoLocalObservacao.Estacao, Latitude = -14.9, Longitude = 13.5 };
        db.LocaisObservacao.Add(local);
        for (var ano = 2001; ano <= 2020; ano++)
            foreach (var (p, ini) in new[] { (1, new DateOnly(ano, 1, 1)), (2, new DateOnly(ano, 1, 6)) })
                db.AcumuladosPentada.Add(new AcumuladoPentada { LocalObservacaoId = local.Id, FonteDadosId = fonte.Id, Inicio = ini, Fim = ini.AddDays(4),
                    PentadaDoAno = p, Milimetros = ano is 2005 or 2015 ? 5m : 20m, DiasComDado = 5, DiasEsperados = 5, CompletudePct = 100m });
        foreach (var p in new[] { 1, 2 })
            db.ClimatologiasPentada.Add(new ClimatologiaPentada { LocalObservacaoId = local.Id, FonteDadosId = fonte.Id, PentadaDoAno = p, AnoInicio = 1991,
                AnoFim = 2020, PercentisJson = "{\"50\": 20}" });
        await db.SaveChangesAsync();
        return (local.Id, fonte.Id);
    }

    [Fact]
    public async Task Backtest_GestorPede_MotorCalcula_OperadorLe_DoisEmVinte()
    {
        var (local, fonte) = await SerieSinteticaAsync();
        var pedido = new { localObservacaoId = local, fonteDadosId = fonte, anoInicio = 2001, anoFim = 2020, mesInicio = 1, diaInicio = 1, duracaoDias = 10 };
        Assert.Equal(HttpStatusCode.Unauthorized, (await Como(null).PostAsJsonAsync("/api/v1/backtest", pedido)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Operador").PostAsJsonAsync("/api/v1/backtest", pedido)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Cliente").PostAsJsonAsync("/api/v1/backtest", pedido)).StatusCode);
        var r = await Como("Gestor").PostAsJsonAsync("/api/v1/backtest", pedido);
        Assert.Equal(HttpStatusCode.Accepted, r.StatusCode);
        var id = (await r.Content.ReadFromJsonAsync<TrabalhoResponse>(Json))!.Id;

        var motor = _factory.Services.GetRequiredService<MotorTrabalhos>();
        Assert.Contains(id, await motor.ReclamarAsync(5, default));
        await motor.ExecutarAsync(id, default);
        var t = (await Como("Operador").GetFromJsonAsync<TrabalhoResponse>($"/api/v1/backtest/{id}", Json))!;
        Assert.Equal(EstadoTrabalho.Concluido, t.Estado);
        var res = t.Resultado!.Value.Deserialize<ResultadoBacktest>(Json)!;
        Assert.Equal(20, res.AnosComDados);
        Assert.Equal((2, 10m), res.Niveis.Where(n => n.Anos > 0).Select(n => (n.Anos, n.FrequenciaPct)).Single());

        Assert.Equal(HttpStatusCode.NotFound, (await Como("Operador").GetAsync($"/api/v1/calibracao/{id}")).StatusCode);   // outro tipo
        Assert.Equal(HttpStatusCode.NotFound, (await Como("Operador").GetAsync($"/api/v1/backtest/{Guid.NewGuid()}")).StatusCode);
    }

    [Fact]
    public async Task Backtest_JanelaForaDasPentadas_400_LocalAlheio_404()
    {
        var (local, fonte) = await SerieSinteticaAsync();
        Assert.Equal(HttpStatusCode.BadRequest, (await Como("Gestor").PostAsJsonAsync("/api/v1/backtest",
            new { localObservacaoId = local, fonteDadosId = fonte, anoInicio = 2001, anoFim = 2020, mesInicio = 1, diaInicio = 3, duracaoDias = 10 })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Como("Gestor").PostAsJsonAsync("/api/v1/backtest",
            new { localObservacaoId = Guid.NewGuid(), fonteDadosId = fonte, anoInicio = 2001, anoFim = 2020, mesInicio = 1, diaInicio = 1, duracaoDias = 10 })).StatusCode);
    }

    [Fact]
    public async Task Calibracao_SoGestorExecuta_ProporAntesDeConcluir409_SemDadosNaoPropoe()
    {
        using var s = _factory.Services.CreateScope();
        var db = s.ServiceProvider.GetRequiredService<AppDbContext>();
        var inamet = await db.FontesDados.Where(f => f.Codigo == "INAMET").Select(f => f.Id).SingleAsync();
        var pedido = new { referenciaFonteDadosId = inamet, regioes = new[] { "CentroSul" }, inicio = "2025-01-01", fim = "2025-03-31" };
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Operador").PostAsJsonAsync("/api/v1/calibracao/executar", pedido)).StatusCode);
        var r = await Como("Gestor").PostAsJsonAsync("/api/v1/calibracao/executar", pedido);
        Assert.Equal(HttpStatusCode.Accepted, r.StatusCode);
        var id = (await r.Content.ReadFromJsonAsync<TrabalhoResponse>(Json))!.Id;
        Assert.Equal(HttpStatusCode.Conflict, (await Como("Gestor").PostAsJsonAsync($"/api/v1/calibracao/{id}/propor-parametros", new { motivo = "teste" })).StatusCode);

        var motor = _factory.Services.GetRequiredService<MotorTrabalhos>();
        Assert.Contains(id, await motor.ReclamarAsync(5, default));
        await motor.ExecutarAsync(id, default);
        var t = (await Como("Operador").GetFromJsonAsync<TrabalhoResponse>($"/api/v1/calibracao/{id}", Json))!;
        Assert.Equal(EstadoTrabalho.Concluido, t.Estado);
        // Sem pares (base de testes vazia): não propõe nada e não mexe nos parâmetros.
        Assert.Equal((HttpStatusCode)422, (await Como("Gestor").PostAsJsonAsync($"/api/v1/calibracao/{id}/propor-parametros", new { motivo = "teste" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Operador").PostAsJsonAsync($"/api/v1/calibracao/{id}/propor-parametros", new { motivo = "teste" })).StatusCode);
        var estado = (await Como("Gestor").GetFromJsonAsync<DadosEstadoResponse>("/api/v1/dados/estado", Json))!;
        Assert.NotNull(estado.UltimaCalibracao);
    }
}
