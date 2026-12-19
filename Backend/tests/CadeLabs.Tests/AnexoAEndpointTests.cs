using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CadeLabs.Application.Demo;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Parametros;
using CadeLabs.Application.Subscricao;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Regras;
using CadeLabs.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CadeLabs.Tests;

public static class ApoliceTeste
{
    /// <summary>Apólice emitida pelos serviços reais no Chipindo (célula CHIRPS).</summary>
    public static async Task<(Guid AgricultorId, Guid PropostaId, ApoliceResponse Apolice)> EmitirDemoAsync(this ApiFactory f, bool terminada, int n = 1, int? ano = null)
    {
        using var s = f.Services.CreateScope();
        using var _ = s.ServiceProvider.GetRequiredService<Application.Services.IAgenteSistema>().Activar();
        return await s.ServiceProvider.GetRequiredService<IDemoFluxoService>().EmitirAsync(
            new($"[DEMO] Teste {n}", $"teste{n}@exemplo.ao", $"TESTE{n:000}", $"92355500{n}"), LocalDemo.Huila, 2m, terminada, default, ano);
    }
}

/// <summary>Anexo A pela API: simulador com as séries CHIRPS do piloto, alternativas, geometria, endosso, imutabilidade, risco e acumulação.</summary>
public class AnexoAEndpointTests : IAsyncLifetime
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

    /// <summary>Cria agricultor, fazenda e parcela de 2 ha sem GPS e devolve o cliente HTTP do agricultor.</summary>
    private async Task<(HttpClient Http, Guid Parcela)> LavraAsync(string provincia = "Huila", string municipio = "Chipindo")
    {
        var gestor = Como("Gestor");
        var ag = await Ler<AgricultorResponse>(await gestor.PostAsJsonAsync("/api/v1/agricultores",
            new { nome = "[DEMO] Ana", email = "ana@exemplo.ao", nif = "009000778LA041", telefone = "923000778" }), HttpStatusCode.Created);
        var fz = await Ler<FazendaResponse>(await gestor.PostAsJsonAsync("/api/v1/fazendas",
            new { agricultorId = ag.Id, nome = "Lavra", areaHectares = 4m, localizacao = new { provincia, municipio } }), HttpStatusCode.Created);
        var pc = await Ler<ParcelaResponse>(await gestor.PostAsJsonAsync("/api/v1/parcelas",
            new { fazendaId = fz.Id, nome = "Milho", cultura = "Milho", areaHectares = 2m }), HttpStatusCode.Created);
        return (Como("Cliente", ag.Id), pc.Id);
    }

    private static Task<HttpResponseMessage> Desenhar(HttpClient http, Guid parcela, LocalDemo local, decimal ha) =>
        http.PutAsJsonAsync($"/api/v1/parcelas/{parcela}/geometria", new { geometria = JsonDocument.Parse(local.Quadrado(ha)).RootElement });

    private static async Task<CotacaoResponse> Cotar(HttpClient http, Guid parcela, AlternativaPremio alternativa = AlternativaPremio.Nenhuma) =>
        await Ler<CotacaoResponse>(await http.PostAsJsonAsync("/api/v1/cotacoes", new { parcelaId = parcela, alternativa = alternativa.ToString() }));

    [Fact]
    public async Task Simulador_PreencheReferenciaPeriodoNormalEPremio_EExplicaAsFalhas()
    {
        var (http, parcela) = await LavraAsync();
        var sem = await Cotar(http, parcela);
        Assert.False(sem.Elegivel);
        Assert.Contains(sem.MotivosRecusa, m => m.Contains("mapa"));

        var p = await Ler<ParcelaResponse>(await Desenhar(http, parcela, LocalDemo.Huila, 2m));
        Assert.InRange(p.AreaMedidaHa!.Value, 1.98m, 2.02m);
        var c = await Cotar(http, parcela);
        Assert.True(c.Elegivel, string.Join(" ", c.MotivosRecusa));
        Assert.Equal("sugerido pelo sistema", c.Referencia!.Sugestao);
        Assert.Equal(TipoFonteChuva.ChirpsGrade, c.Referencia.Tipo); // sem estação a menos de 20 km: célula, com λ = 0,40
        Assert.Equal(0.40m, c.Premio!.Lambda);
        Assert.Equal(500_000m, c.Capital); // 2 ha × 250 000
        Assert.Equal((11, 1, 3, 31), (c.Periodo!.Inicio.Month, c.Periodo.Inicio.Day, c.Periodo.Fim.Month, c.Periodo.Fim.Day));
        Assert.StartsWith($"Em {c.Risco!.AnosComPagamento} de {c.Risco.AnosTotal} anos teria recebido algo", c.Risco.Frase);
        Assert.Equal(Math.Round(500_000m * c.Risco.PerdaEsperada, 2), c.Premio.PremioPuro);
        Assert.Empty(c.Premio.Ajustes);

        // Polígono muito menor do que a área declarada: 2 ha > 1,2 × 1 ha.
        await Ler<ParcelaResponse>(await Desenhar(http, parcela, LocalDemo.Huila, 1m));
        Assert.Contains(CondicoesSubscricao.Falhas((await Cotar(http, parcela)).Condicoes), x => x.Codigo == CondicoesSubscricao.Area);
        // Fora das três províncias (Huambo).
        await Ler<ParcelaResponse>(await Desenhar(http, parcela, new(Provincia.Huambo, "", -12.78, 15.74), 2m));
        Assert.Contains(CondicoesSubscricao.Falhas((await Cotar(http, parcela)).Condicoes), x => x.Codigo == CondicoesSubscricao.Provincia);
        // Desenho inválido, e a parcela de outra pessoa.
        Assert.Equal(HttpStatusCode.BadRequest, (await http.PutAsJsonAsync($"/api/v1/parcelas/{parcela}/geometria", new { geometria = new { type = "LineString" } })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Desenhar(Como("Cliente", Guid.NewGuid()), parcela, LocalDemo.Huila, 2m)).StatusCode);
    }

    [Fact]
    public async Task AcimaDe12PorCento_NaoVende_EPropoeAsDuasAlternativas()
    {
        var (http, parcela) = await LavraAsync("IcoloEBengo", "Quiminha");
        // Procura, perto de Catete, uma célula acima do máximo em que as duas alternativas resolvem.
        CotacaoResponse? c = null;
        foreach (var (lat, lon) in new[] { (-9.10, 13.70), (-9.20, 13.80), (-9.30, 13.90), (-9.00, 13.60), (-9.40, 14.00), (-9.50, 13.70) })
        {
            await Ler<ParcelaResponse>(await Desenhar(http, parcela, new(Provincia.IcoloEBengo, "", lat, lon), 2m));
            c = await Cotar(http, parcela);
            if (c.Alternativas.Count == 2) break;
        }
        Assert.Equal(2, c!.Alternativas.Count);
        Assert.False(c.Elegivel);
        Assert.Contains(CondicoesSubscricao.Falhas(c.Condicoes), x => x.Codigo == CondicoesSubscricao.Taxa);
        Assert.All(c.Alternativas, a => Assert.InRange(a.TaxaComercialPct, 0.01m, 12m));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await http.PostAsJsonAsync("/api/v1/propostas", new { parcelaId = parcela })).StatusCode);

        var a = await Cotar(http, parcela, AlternativaPremio.CapitalReduzido);
        Assert.True(a.Elegivel, string.Join(" ", a.MotivosRecusa));
        Assert.True(a.Capital < c.Capital);
        Assert.Equal(c.Limites.Select(l => l.LimitePct), a.Limites.Select(l => l.LimitePct));
        var b = await Cotar(http, parcela, AlternativaPremio.LimitesReduzidos);
        Assert.True(b.Elegivel, string.Join(" ", b.MotivosRecusa));
        Assert.Equal(c.Capital, b.Capital);
        Assert.True(b.Limites.Single(l => l.Nome == "Seca ligeira").LimitePct <= 65m);
        Assert.Equal(140m, b.Limites.Single(l => l.Nome == "Excesso ligeiro").LimitePct);
        Assert.True(b.Premio!.PremioComercial < c.Premio!.PremioComercial);
    }

    [Fact]
    public async Task AjusteLigadoPeloGestor_ApareceSeparado_EOPremioComercialNaoMuda()
    {
        var (http, parcela) = await LavraAsync();
        await Ler<ParcelaResponse>(await Desenhar(http, parcela, LocalDemo.Huila, 2m));
        async Task<CotacaoResponse> ComAgua() => await Ler<CotacaoResponse>(await http.PostAsJsonAsync("/api/v1/cotacoes", new { parcelaId = parcela, fonteAgua = true }));
        var desligado = await ComAgua();
        Assert.Empty(desligado.Premio!.Ajustes);
        using (var s = _factory.Services.CreateScope())
        {
            var db = s.ServiceProvider.GetRequiredService<AppDbContext>();
            (await db.ParametrosActuariais.SingleAsync(x => x.Codigo == CodigosParametros.AjusteAguaActivo)).Valor = 1m;
            (await db.ParametrosActuariais.SingleAsync(x => x.Codigo == CodigosParametros.AjusteAguaFactor)).Valor = 0.9m;
            await db.SaveChangesAsync();
        }
        var ligado = await ComAgua();
        Assert.Equal(0.9m, Assert.Single(ligado.Premio!.Ajustes).Factor);
        Assert.Equal(desligado.Premio.PremioComercial, ligado.Premio.PremioComercial);
        Assert.True(ligado.Premio.ValorAjustes < 0);
        Assert.Equal(desligado.Limites, ligado.Limites); // a indemnização não muda
    }

    [Fact]
    public async Task ApoliceEmitida_TemTudo_EImutavel_EMudaPorEndosso()
    {
        var (agricultor, _, a) = await _factory.EmitirDemoAsync(terminada: false);
        var c = a.Condicoes!;
        Assert.Equal(6, c.Limites.Count);
        Assert.True(c.NormalMm > 0 && c.Premio.PremioPuro > 0 && c.Contingencia.Count > 0);
        Assert.False(string.IsNullOrEmpty(c.Versoes.Parametros) || string.IsNullOrEmpty(c.Versoes.Dados) || string.IsNullOrEmpty(c.FonteConfirmacao));

        using (var s = _factory.Services.CreateScope())
        {
            var db = s.ServiceProvider.GetRequiredService<AppDbContext>();
            (await db.Apolices.SingleAsync(x => x.Id == a.Id)).Capital += 1m;
            Assert.Equal(RegrasApolice.Imutavel, (await Assert.ThrowsAsync<ConflitoException>(() => db.SaveChangesAsync())).Codigo);
        }

        var url = $"/api/v1/apolices/{a.Id}/endossos";
        var pedido = new { motivo = "Mudou de telefone.", alteracoes = new[] { new { campo = "telefone", antes = "923", depois = "924" } } };
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Cliente", agricultor).PostAsJsonAsync(url, pedido)).StatusCode);
        var r = await Como("Gestor").PostAsJsonAsync(url, pedido);
        Assert.True(r.IsSuccessStatusCode, await r.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.BadRequest, (await Como("Gestor").PostAsJsonAsync(url, new { motivo = "", alteracoes = Array.Empty<object>() })).StatusCode);
        var e = Assert.Single(await Ler<List<EndossoResponse>>(await Como("Cliente", agricultor).GetAsync(url)));
        Assert.Equal((1, "telefone"), (e.Numero, e.Alteracoes[0].Campo));
        Assert.Equal(HttpStatusCode.NotFound, (await Como("Cliente", Guid.NewGuid()).GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task Acumulacao_ContaOContrato_EOLimiteDaCelulaBloqueia_SoNossaVe()
    {
        await _factory.EmitirDemoAsync(terminada: false);
        var ac = await Ler<AcumulacaoResponse>(await Como("Gestor").GetAsync("/api/v1/risco/acumulacao"));
        Assert.Equal((500_000m, 50_000_000m, 1), (ac.Celulas.Single().Capital, ac.Celulas.Single().Limite, ac.Celulas.Single().Contratos));
        Assert.Equal(500_000m, ac.Regioes.Single(r => r.Codigo == "Huila").Capital);
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Cliente", Guid.NewGuid()).GetAsync("/api/v1/risco/acumulacao")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Cliente", Guid.NewGuid()).GetAsync("/api/v1/risco/localizacoes")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Como("Gestor").GetAsync("/api/v1/risco/localizacoes")).StatusCode);

        using (var s = _factory.Services.CreateScope())
        {
            var db = s.ServiceProvider.GetRequiredService<AppDbContext>();
            (await db.ParametrosActuariais.SingleAsync(x => x.Codigo == CodigosParametros.AcumulacaoCelulaAoa)).Valor = 900_000m;
            await db.SaveChangesAsync();
        }
        var (http, parcela) = await LavraAsync();
        await Ler<ParcelaResponse>(await Desenhar(http, parcela, LocalDemo.Huila, 2m));
        Assert.Contains(CondicoesSubscricao.Falhas((await Cotar(http, parcela)).Condicoes), x => x.Codigo == CondicoesSubscricao.AcumulacaoCelula);
    }
}
