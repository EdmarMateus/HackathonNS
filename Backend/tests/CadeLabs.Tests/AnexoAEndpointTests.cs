using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CadeLabs.Application.Calculators;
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
    private async Task<(HttpClient Http, Guid Parcela)> LavraAsync(string provincia = "Huila", string municipio = "Chipindo", Cultura cultura = Cultura.Milho)
    {
        var gestor = Como("Gestor");
        var ag = await Ler<AgricultorResponse>(await gestor.PostAsJsonAsync("/api/v1/agricultores",
            new { nome = "[DEMO] Ana", email = "ana@exemplo.ao", nif = "009000778LA041", telefone = "923000778" }), HttpStatusCode.Created);
        var fz = await Ler<FazendaResponse>(await gestor.PostAsJsonAsync("/api/v1/fazendas",
            new { agricultorId = ag.Id, nome = "Lavra", areaHectares = 4m, localizacao = new { provincia, municipio } }), HttpStatusCode.Created);
        var pc = await Ler<ParcelaResponse>(await gestor.PostAsJsonAsync("/api/v1/parcelas",
            new { fazendaId = fz.Id, nome = "Talhão", cultura = cultura.ToString(), areaHectares = 2m }), HttpStatusCode.Created);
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
        Assert.StartsWith($"Em {c.Risco!.AnosComPagamento} de {c.Risco.AnosTotal} anos com dados teria recebido algo", c.Risco.Frase);
        Assert.Equal(Math.Round(500_000m * c.Risco.PerdaEsperada, 2), c.Premio.PremioPuro);
        Assert.Empty(c.Premio.Ajustes);
        Assert.Equal((2m, p.AreaMedidaHa), (c.AreaDeclaradaHa, c.AreaMedidaHa));
        Assert.Equal((EstadoSinalGgpn.SemDados, "2026-10"), (c.SinalGgpn!.Estado, c.SinalGgpn.Mes)); // as leituras são anteriores à campanha
        Assert.NotNull(c.SinalGgpn.Spi3);
        Assert.Null(c.Condicoes.Single(x => x.Codigo == CondicoesSubscricao.Revisao).Cumprida); // só uma fonte: não verificável
        Assert.True(c.Terreno!.PctApta == 100m && c.Terreno.Ndvi > 0.15m);

        // O capital conta a menor das áreas: declarada 2 ha, medida 1,8 ha.
        var m = await Ler<ParcelaResponse>(await Desenhar(http, parcela, LocalDemo.Huila, 1.8m));
        Assert.Equal(Math.Round(m.AreaMedidaHa!.Value * 250_000m, 2), (await Cotar(http, parcela)).Capital);

        // Polígono muito menor do que a área declarada: 2 ha > 1,2 × 1 ha.
        await Ler<ParcelaResponse>(await Desenhar(http, parcela, LocalDemo.Huila, 1m));
        Assert.Contains(CondicoesSubscricao.Falhas((await Cotar(http, parcela)).Condicoes), x => x.Codigo == CondicoesSubscricao.Area);
        // Fora das três províncias (Huambo).
        var fora = await Desenhar(http, parcela, new(Provincia.Huambo, "", -12.78, 15.74), 2m);
        Assert.Equal(HttpStatusCode.BadRequest, fora.StatusCode);
        Assert.Contains("Fora da zona coberta pelo piloto", await fora.Content.ReadAsStringAsync());
        // Desenho inválido, e a parcela de outra pessoa.
        Assert.Equal(HttpStatusCode.BadRequest, (await http.PutAsJsonAsync($"/api/v1/parcelas/{parcela}/geometria", new { geometria = new { type = "LineString" } })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Desenhar(Como("Cliente", Guid.NewGuid()), parcela, LocalDemo.Huila, 2m)).StatusCode);
    }

    [Fact]
    public async Task Parcela_GuardaDesenhoProvinciaReferenciaEFonteDeAgua()
    {
        var (http, parcela) = await LavraAsync();
        var p = await Ler<ParcelaResponse>(await http.PutAsJsonAsync($"/api/v1/parcelas/{parcela}", new
        {
            nome = "Talhão novo", geometria = JsonDocument.Parse(LocalDemo.Huila.Quadrado(2m)).RootElement, fonteAgua = new { tipo = "Rio", todoOAno = true }
        }));
        Assert.Equal(("Talhão novo", Provincia.Huila, "Chipindo"), (p.Nome, p.Provincia, p.Municipio)); // município da fazenda
        Assert.False(p.Referencia!.Estacao);
        Assert.NotEmpty(p.Referencia.Motivo);
        Assert.Equal((TipoFonteAgua.Rio, true), (p.FonteAgua!.Tipo, p.FonteAgua.TodoOAno));

        // Outra província: o município da fazenda deixa de servir; o indicado tem de ser dessa província.
        object Pedido(string municipio) => new { geometria = JsonDocument.Parse(LocalDemo.CuanzaSul.Quadrado(2m)).RootElement, municipio };
        Assert.Equal(HttpStatusCode.BadRequest, (await http.PutAsJsonAsync($"/api/v1/parcelas/{parcela}", Pedido("Chipindo"))).StatusCode);
        p = await Ler<ParcelaResponse>(await http.PutAsJsonAsync($"/api/v1/parcelas/{parcela}", Pedido("Cela")));
        Assert.Equal((Provincia.CuanzaSul, "Cela"), (p.Provincia, p.Municipio));
        Assert.Equal(TipoFonteAgua.Rio, p.FonteAgua!.Tipo); // não foi enviada: fica

        using var limites = JsonDocument.Parse(await _factory.CreateClient().GetStringAsync("/api/v1/catalogos/limites-piloto"));
        Assert.Equal(3, limites.RootElement.GetProperty("features").GetArrayLength());
    }

    private async Task ParametroAsync(string codigo, decimal valor)
    {
        using var s = _factory.Services.CreateScope();
        var db = s.ServiceProvider.GetRequiredService<AppDbContext>();
        (await db.ParametrosActuariais.SingleAsync(x => x.Codigo == codigo)).Valor = valor;
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task AcimaDoMaximo_NaoVende_EPropoeAsAlternativasComATaxaReal()
    {
        var (http, parcela) = await LavraAsync();
        await Ler<ParcelaResponse>(await Desenhar(http, parcela, LocalDemo.Huila, 2m));
        // Com os limites de excesso mais perto da normal, é o excesso que encarece: sem ele, a taxa volta a caber.
        for (var g = 1; g <= 3; g++) await ParametroAsync(CodigosParametros.ExcessoLimitePct(g), 100m + 5m * g);
        var padrao = await Cotar(http, parcela);
        var maximo = padrao.Premio!.TaxaComercialPct - 0.01m;
        await ParametroAsync(CodigosParametros.TaxaComercialMaxPct, maximo);

        var c = await Cotar(http, parcela);
        Assert.False(c.Elegivel);
        Assert.Contains(CondicoesSubscricao.Falhas(c.Condicoes), x => x.Codigo == CondicoesSubscricao.Taxa);
        Assert.Equal(AlternativaPremio.SoSeca, c.Alternativas[0].Codigo);
        Assert.DoesNotContain(c.Alternativas, a => a.Codigo == AlternativaPremio.CapitalReduzido);
        Assert.All(c.Alternativas, a =>
        {
            Assert.Equal(Math.Round(a.PremioComercial / a.Capital * 100m, 2), a.TaxaComercialPct);
            Assert.True(a.Vendavel == a.TaxaComercialPct <= maximo, $"{a.Codigo}: {a.TaxaComercialPct} (máximo {maximo})");
        });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await http.PostAsJsonAsync("/api/v1/propostas", new { parcelaId = parcela })).StatusCode);
        // Segurar menos baixa o valor a pagar, não a taxa: continua acima do máximo.
        var menos = await Ler<CotacaoResponse>(await http.PostAsJsonAsync("/api/v1/cotacoes", new { parcelaId = parcela, capital = c.Capital / 2m }));
        Assert.Contains(CondicoesSubscricao.Falhas(menos.Condicoes), x => x.Codigo == CondicoesSubscricao.Taxa);

        var seca = await Cotar(http, parcela, AlternativaPremio.SoSeca);
        Assert.True(seca.Elegivel, string.Join(" ", seca.MotivosRecusa));
        Assert.Equal(c.Capital, seca.Capital);
        Assert.All(seca.Limites, l => Assert.Equal(TipoEventoIndice.Seca, l.Tipo));
        Assert.True(seca.Risco!.PerdaEsperada < c.Risco!.PerdaEsperada && seca.Premio!.PremioComercial < c.Premio!.PremioComercial);
        Assert.Equal(HttpStatusCode.Created, (await http.PostAsJsonAsync("/api/v1/propostas", new { parcelaId = parcela, alternativa = "SoSeca" })).StatusCode);

        Assert.Equal(HttpStatusCode.BadRequest, (await http.PostAsJsonAsync("/api/v1/cotacoes", new { parcelaId = parcela, alternativa = "CapitalReduzido" })).StatusCode);
    }

    [Fact]
    public async Task AlternativaQueContinuaAcimaDoMaximo_MostraSe_MasNaoSeVende()
    {
        var (http, parcela) = await LavraAsync();
        await Ler<ParcelaResponse>(await Desenhar(http, parcela, LocalDemo.Huila, 2m));
        // Aqui só a seca pagou: tirar o excesso não baixa a taxa; baixar os limites de seca baixa.
        await ParametroAsync(CodigosParametros.TaxaComercialMaxPct, (await Cotar(http, parcela)).Premio!.TaxaComercialPct - 0.01m);
        var c = await Cotar(http, parcela);
        Assert.Equal([(AlternativaPremio.SoSeca, false), (AlternativaPremio.LimitesReduzidos, true)], c.Alternativas.Select(a => (a.Codigo, a.Vendavel)));
        // A que não baixa o preço di-lo; a sugerida é a que se vende.
        Assert.Equal((0m, false), (c.Alternativas[0].PoupancaAoa, c.Alternativas[0].Sugerida));
        Assert.Contains("O preço não baixa", c.Alternativas[0].EmTroca);
        Assert.True(c.Alternativas[1] is { Sugerida: true, PoupancaAoa: > 0m });
        Assert.True(c.Alternativas[1].AnosComPagamento <= c.Risco!.AnosComPagamento);
        Assert.Contains(c.ComoPagarMenos, s => s.Titulo == "Segurar só uma parte" && s.APagar < c.Premio!.APagar);
        Assert.Contains(c.ComoPagarMenos, s => s.Titulo == "Água perto da lavra");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await http.PostAsJsonAsync("/api/v1/propostas", new { parcelaId = parcela, alternativa = "SoSeca" })).StatusCode);

        var b = await Cotar(http, parcela, AlternativaPremio.LimitesReduzidos);
        Assert.True(b.Elegivel, string.Join(" ", b.MotivosRecusa));
        Assert.True(b.Limites.Single(l => l.Nome == "Seca ligeira").LimitePct <= 65m);
        Assert.Equal(140m, b.Limites.Single(l => l.Nome == "Excesso ligeiro").LimitePct);
    }

    [Fact]
    public async Task SoloNaoApto_IcoloEBengo_EAreaConstruida_RecusamComOMotivo()
    {
        var (http, parcela) = await LavraAsync();
        async Task<CondicaoSubscricao> Falha(double lat, double lon, Provincia p)
        {
            await Ler<ParcelaResponse>(await Desenhar(http, parcela, new(p, "", lat, lon), 2m));
            var c = await Cotar(http, parcela);
            Assert.False(c.Elegivel);
            Assert.Null(c.Premio);
            return Assert.Single(CondicoesSubscricao.Falhas(c.Condicoes));
        }
        var gabela = await Falha(-10.85, 14.38, Provincia.CuanzaSul);
        Assert.Equal(CondicoesSubscricao.Aptidao, gabela.Codigo);
        Assert.StartsWith("O solo desta zona não é apto para milho segundo o GGPN", gabela.Mensagem);
        Assert.StartsWith("Em Icolo e Bengo, 0 % do solo é apto para milho segundo o GGPN", (await Falha(-9.20, 13.80, Provincia.IcoloEBengo)).Mensagem);
        Assert.Equal(CondicoesSubscricao.Vegetacao, (await Falha(-14.917, 13.492, Provincia.Huila)).Codigo); // centro do Lubango

        var l = await Ler<List<CulturasProvinciaResponse>>(await http.GetAsync("/api/v1/catalogos/culturas-por-provincia"));
        Assert.Equal((0, CondicoesSubscricao.SemCulturas), (l.Single(x => x.Provincia == Provincia.IcoloEBengo).Culturas.Count, l.Single(x => x.Provincia == Provincia.IcoloEBengo).Aviso));
        Assert.Equal([Cultura.Milho, Cultura.Feijao, Cultura.BatataDoce], l.Single(x => x.Provincia == Provincia.Huila).Culturas.Select(x => x.Codigo));
    }

    [Theory]
    [InlineData(Cultura.Feijao, 3, 1, 400_000)]
    [InlineData(Cultura.BatataDoce, 4, 10, 600_000)]
    public async Task OutrasCulturasDoPiloto_CotamComOSeuPeriodoECusto(Cultura cultura, int mes, int dia, int capital)
    {
        var (http, parcela) = await LavraAsync(cultura: cultura);
        await Ler<ParcelaResponse>(await Desenhar(http, parcela, LocalDemo.Huila, 2.1m));
        var c = await Cotar(http, parcela);
        Assert.NotNull(c.Premio);
        Assert.Equal((11, 1, mes, dia), (c.Periodo!.Inicio.Month, c.Periodo.Inicio.Day, c.Periodo.Fim.Month, c.Periodo.Fim.Day));
        Assert.Equal((capital, cultura), (c.Capital, c.Cultura));
        Assert.NotNull(c.Produto);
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
