using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Parametros;
using CadeLabs.Application.Services;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Regras;
using CadeLabs.Infrastructure.Persistence.Seed;

namespace CadeLabs.Tests;

/// <summary>Fluxo real: produto de excesso de chuva, chuva lida das pêntadas, prémio por níveis e explicação da cotação.</summary>
public class FluxoRealEndpointTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private readonly ApiFactory _factory = new();

    public async Task InitializeAsync()
    {
        await _factory.SemearAsync();
        await CoberturaTeste.EstacaoHuilaAsync(_factory); // a cobertura mínima pede uma estação com série em Huíla
    }
    public Task DisposeAsync() { _factory.Dispose(); return Task.CompletedTask; }

    private HttpClient Gestor()
    {
        var http = _factory.CreateClient();
        http.DefaultRequestHeaders.Add("X-Demo-Perfil", "Gestor");
        return http;
    }

    [Fact]
    public async Task ExcessoChuva_DePontaAPonta_AprovadoEPago_DepoisSemDadosEExplicacaoDaCotacao()
    {
        var http = Gestor();
        var r = await http.PostAsync("/api/v1/demo/fluxo/ExcessoChuva", null);
        var corpo = await r.Content.ReadAsStringAsync();
        Assert.True(r.StatusCode == HttpStatusCode.OK, corpo);
        var fluxo = JsonSerializer.Deserialize<DemoFluxoResponse>(corpo, Json)!;

        // Produto de excesso (escolhido pelo id), não o de seca da cultura.
        var produtos = (await http.GetFromJsonAsync<List<ProdutoResponse>>("/api/v1/produtos", Json))!;
        var excesso = produtos.Single(p => p.Id == fluxo.Proposta.ProdutoId);
        Assert.Contains("Excesso", excesso.Nome);

        // 261 de 180 mm = 145 %: a meio entre o gatilho (130 %) e a saída (160 %) → 50 % do capital, aprovado e pago (simulação).
        Assert.Equal(EstadoEventoSinistro.Pago, fluxo.Evento.Estado);
        Assert.Null(fluxo.Evento.Nivel);
        Assert.Equal(fluxo.Apolice.Capital / 2, fluxo.Evento.ValorCalculado);
        Assert.Equal("manual", fluxo.Evento.OrigemDados);
        Assert.Contains(fluxo.Evento.Passos, p => p.Contains("manual"));
        Assert.True((await http.GetFromJsonAsync<RecalculoEventoResponse>($"/api/v1/eventos/{fluxo.Evento.Id}/recalculo", Json))!.Igual);
        var texto = await http.GetStringAsync($"/api/v1/explicacao?tipo=evento&id={fluxo.Evento.Id}&formato=texto");
        Assert.Contains("Excesso de chuva", texto);
        Assert.Contains("manual", texto);

        // Sem chuva e normal no pedido: lê as pêntadas; a demonstração não as tem → SEM_DADOS_NA_JANELA, nada calculado.
        var sem = await http.PostAsJsonAsync("/api/v1/eventos/gerar",
            new { apoliceId = fluxo.Apolice.Id, janelaInicio = "2026-11-01", janelaFim = "2026-11-30" });
        Assert.Equal(HttpStatusCode.BadRequest, sem.StatusCode);
        Assert.Contains(ChuvaJanelaService.SemDados, await sem.Content.ReadAsStringAsync());

        // Explicação da cotação sem proposta: os parâmetros da cotação em vez de um id.
        var url = $"/api/v1/explicacao?tipo=cotacao&parcelaId={fluxo.Proposta.ParcelaId}&produtoId={excesso.Id}&capital=400000" +
                  $"&dataSementeira={fluxo.Proposta.DataSementeira:yyyy-MM-dd}";
        var exp = (await http.GetFromJsonAsync<ExplicacaoCadeiaResponse>(url, Json))!;
        Assert.Equal("cotacao", exp.Tipo);
        Assert.Equal(18_457.60m, exp.Resultado.Valor); // 400 000 × 3,5 % = 14 000; + 28 % = 17 920; + 3 % = 18 457,60
        Assert.Contains(exp.Parametros, p => p.Codigo == CodigosParametros.ExcessoGatilhoPctNormal);
        var semParcela = await http.GetAsync("/api/v1/explicacao?tipo=cotacao");
        Assert.Equal(HttpStatusCode.BadRequest, semParcela.StatusCode);
    }
}

public class FluxoRealTests
{
    private static EntradasSinistro Excesso(decimal chuva, decimal margem = 5m) =>
        new(400_000m, 0m, chuva, null, 180m, [], margem, 10m, 1_000_000m, EstadoConsensoJanela.Concordante, true, null,
            new RegraExcesso(130m, 160m));

    [Theory]
    [InlineData(261, 200_000, EstadoEventoSinistro.Aprovado)]  // 145 % → 50 %
    [InlineData(200, 0, EstadoEventoSinistro.Rejeitado)]       // 111 % → abaixo do gatilho
    [InlineData(306, 400_000, EstadoEventoSinistro.Aprovado)]  // 170 % → acima da saída: capital todo
    [InlineData(236, 14_814.81, EstadoEventoSinistro.EmRevisao)] // 2 mm acima do gatilho (234 mm): limítrofe, vai à revisão
    public void Excesso_PagaEmLinhaRectaEntreGatilhoESaida(int chuva, double valor, EstadoEventoSinistro estado)
    {
        var r = SinistroCalculator.Avaliar(Excesso(chuva));
        Assert.Equal((decimal)valor, r.Valor);
        Assert.Equal(estado, r.Estado);
        Assert.Null(r.Nivel);
    }

    [Fact]
    public void Excesso_SaidaAbaixoDoGatilho_Invalida()
    {
        var e = Excesso(261m) with { Excesso = new RegraExcesso(160m, 130m) };
        Assert.Equal(RegraExcesso.Invalida, Assert.Throws<ValidacaoException>(() => SinistroCalculator.Avaliar(e)).Codigo);
    }

    // ---- Prémio por níveis (ponto 3) ----

    private static (FontesObservacoesFalsos Repo, ProdutoSeguro Produto) ProdutoComNiveis(bool ligar)
    {
        var repo = new FontesObservacoesFalsos();
        var produto = new ProdutoSeguro { Nome = "Milho", Cultura = Cultura.Milho, TaxaPremio = 0.042m, MargemPercentual = 0.28m, ImpostoPercentual = 0.03m, Versao = 2 };
        if (!ligar) return (repo, produto);
        // Aceitação do T2: 70/55/40 % da normal, 25/50/100 % do capital, 8/5/2 % de probabilidade, carregamento 40 %.
        var valores = new Dictionary<string, decimal> { [CodigosParametros.CarregamentoTotalPct] = 40m };
        foreach (var (n, l, c, p) in new[] { (1, 70m, 25m, 8m), (2, 55m, 50m, 5m), (3, 40m, 100m, 2m) })
        {
            valores[CodigosParametros.NivelLimitePctNormal(n)] = l;
            valores[CodigosParametros.NivelCapitalPct(n)] = c;
            valores[CodigosParametros.NivelProbabilidadePct(n)] = p;
        }
        foreach (var (codigo, valor) in valores)
        {
            repo.VersoesParametros.Add(new ParametroActuarialVersao { Codigo = codigo, Versao = 3, Valor = valor });
            repo.Ligacoes.Add(new LigacaoParametro { EntidadeTipo = TipoEntidadeParametro.Produto, EntidadeId = produto.Id, ParametroCodigo = codigo, VersaoParametro = 3 });
        }
        return (repo, produto);
    }

    [Fact]
    public async Task PremioPorNiveis_ComNiveisLigados_Da18200()
    {
        var (repo, produto) = ProdutoComNiveis(ligar: true);
        var p = await PremioProduto.CalcularAsync(200_000m, produto, repo, default);
        Assert.Equal(18_200.00m, p.Total);
        Assert.Equal(13_000.00m, p.Puro);
        Assert.Equal(5_200.00m, p.Margem);
        Assert.Equal(0m, p.Imposto);
        Assert.Contains(p.Passos, x => x.Contains("NIVEL_1_CAPITAL_PCT v3"));
    }

    [Fact]
    public async Task PremioPorNiveis_SemNiveisLigados_MantemATaxaDoProduto()
    {
        var (repo, produto) = ProdutoComNiveis(ligar: false);
        var p = await PremioProduto.CalcularAsync(200_000m, produto, repo, default);
        Assert.Equal(PremioCalculator.Calcular(200_000m, produto).Total, p.Total);
    }

    // ---- Chuva da janela (ponto 2) ----

    private sealed class FonteChuvaFalsa(LocalObservacao local) : IFonteChuvaService
    {
        public Task<Application.Models.FonteChuva?> EscolherAsync(Domain.ValueObjects.Localizacao l, decimal r, CancellationToken ct) => throw new NotSupportedException();
        public Task<EstacaoMeteorologica> GarantirAsync(Application.Models.FonteChuva f, CancellationToken ct) => throw new NotSupportedException();
        public Task<EstacaoMeteorologica> GarantirCelulaAsync(string id, Provincia? p, CancellationToken ct) => throw new NotSupportedException();
        public Task<LocalObservacao?> LocalDeObservacaoAsync(Guid estacaoId, CancellationToken ct) => Task.FromResult<LocalObservacao?>(local);
    }

    private sealed class ConsensoFalso(ConsensoResponse r) : IConsensoService
    {
        public Task<ConsensoResponse> CalcularAsync(Provincia p, Guid l, DateOnly i, DateOnly f, CancellationToken ct) => Task.FromResult(r);
    }

    private sealed class VolumeFalso : IRepositorioVolume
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

    private static readonly DateOnly Inicio = new(2027, 1, 1), Fim = new(2027, 1, 10);

    private static (ChuvaJanelaService S, Apolice A, VolumeFalso V) Leitor(bool segundaPentadaIncompleta = false)
    {
        var dados = new FontesObservacoesFalsos();
        dados.Parametros.AddRange(ParametrosActuariaisSeed.Catalogo); // normal 1991–2020, percentil 50
        var chirps = new FonteDados { Codigo = "CHIRPS" };
        var era5 = new FonteDados { Codigo = "ERA5LAND" };
        dados.Fontes.AddRange([chirps, era5]);
        var local = new LocalObservacao { Codigo = "INAMET-LUBANGO", Provincia = Provincia.Huila };
        var v = new VolumeFalso();
        foreach (var (i, ini, mm, normal) in new[] { (1, Inicio, 5m, 18m), (2, Inicio.AddDays(5), 7m, 22m) })
        {
            v.Acumulados.Add(new AcumuladoPentada { LocalObservacaoId = local.Id, FonteDadosId = chirps.Id, Inicio = ini, Fim = ini.AddDays(4),
                PentadaDoAno = i, Milimetros = mm, CompletudePct = segundaPentadaIncompleta && i == 2 ? 60m : 100m });
            v.Climas.Add(new ClimatologiaPentada { LocalObservacaoId = local.Id, FonteDadosId = chirps.Id, PentadaDoAno = i, AnoInicio = 1991, AnoFim = 2020,
                PercentisJson = $"{{\"10\": 1.0, \"50\": {normal}}}" });
        }
        var pentadas = new[] { (Inicio, 5m, 6m), (Inicio.AddDays(5), 7m, 9m) }.Select(x => new PentadaConsensoResponse(x.Item1, x.Item1.AddDays(4), x.Item2,
            new ValorFonteConsensoResponse("CHIRPS", PapelFonte.Principal, x.Item2, false, 0m),
            [new ValorFonteConsensoResponse("ERA5LAND", PapelFonte.Confirmacao, x.Item3, false, x.Item3 - x.Item2)], "")).ToList();
        var s = new ChuvaJanelaService(new FonteChuvaFalsa(local), new EstacaoRepositorioFalso(),
            new ConsensoFalso(new ConsensoResponse(Provincia.Huila, local.Codigo, Inicio, Fim, pentadas)), v, dados, dados, new RelogioFixo(new DateOnly(2027, 2, 1)));
        return (s, new Apolice { EstacaoId = Guid.NewGuid() }, v);
    }

    [Fact]
    public async Task ChuvaDaJanela_SomaPentadasENormal_ComConfirmacaoEEvidencia()
    {
        var (s, a, _) = Leitor();
        var r = await s.LerAsync(a, Inicio, Fim, default);
        Assert.Equal(12m, r.ChuvaMm);
        Assert.Equal(40m, r.NormalMm);
        Assert.Equal(15m, r.ConfirmacaoMm);
        Assert.Equal(EstadoConsensoJanela.Concordante, r.Consenso);
        Assert.Equal("CHIRPS", r.Fonte);
        Assert.Equal(4, r.Evidencia.Count); // cabeçalho + 2 pêntadas + consenso
    }

    [Fact]
    public async Task ChuvaDaJanela_PentadaIncompleta_SemDadosNaJanela()
    {
        var (s, a, _) = Leitor(segundaPentadaIncompleta: true);
        var ex = await Assert.ThrowsAsync<ValidacaoException>(() => s.LerAsync(a, Inicio, Fim, default));
        Assert.Equal(ChuvaJanelaService.SemDados, ex.Codigo);
    }

    [Fact]
    public async Task ChuvaDaJanela_ForaDasPentadas_SemDadosNaJanela()
    {
        var (s, a, _) = Leitor();
        var ex = await Assert.ThrowsAsync<ValidacaoException>(() => s.LerAsync(a, Inicio.AddDays(1), Fim, default));
        Assert.Equal(ChuvaJanelaService.SemDados, ex.Codigo);
    }
}
