using System.Text.Json;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.Parametros;
using CadeLabs.Application.Subscricao;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Tests;

/// <summary>Anexo A: risco (A.2), prémio (A.3 e o exemplo de A.8), condições de subscrição (A.4) e tabela (A.5). Funções puras.</summary>
public class AnexoATests
{
    // ---- A.8 e A.3 ----

    [Fact]
    public void ExemploA8_TrintaAnos_DaPE_Sigma_EPremios()
    {
        // 30 anos: 3 com 25 % e 1 com 50 %.
        var (pe, sigma) = RiscoCalculator.MediaEDesvio([0.25m, 0.25m, 0.25m, 0.50m, .. Enumerable.Repeat(0m, 26)]);
        Assert.Equal(4.17m, Math.Round(pe * 100m, 2));
        Assert.Equal(11.33m, Math.Round(sigma * 100m, 2));

        var p = PremioCalculator.Calcular(500_000m, pe, sigma, Fixtures.RegrasPremio);
        // O anexo arredonda PE e σ antes de multiplicar (37 833 e 50 444): com a precisão toda dá mais 2 a 3 Kz.
        Assert.InRange(p.PremioRisco, 37_833m - 5m, 37_833m + 5m);
        Assert.InRange(p.PremioComercial, 50_444m - 5m, 50_444m + 5m);
        Assert.InRange(p.TaxaComercialPct, 10.08m, 10.10m);
        Assert.False(p.AcimaDaTaxaMaxima);
    }

    [Fact]
    public void Premio_CamadasImpostosMinimo_EAjustesSeparados()
    {
        var r = Fixtures.RegrasPremio with { ImpostosPct = 10m };
        var p = PremioCalculator.Calcular(500_000m, 0.04m, 0.10m, r, [new AjustePremio("AGUA", "Fonte de água declarada", 0.9m)]);
        Assert.Equal(20_000m, p.PremioPuro);                       // C × PE
        Assert.Equal(35_000m, p.PremioRisco);                      // C × (PE + 0,30 × σ)
        Assert.Equal(46_666.67m, p.PremioComercial);               // ÷ (1 − 25 %): o ajuste não lhe mexe
        Assert.Equal(-4_666.67m, p.ValorAjustes);
        Assert.Equal(4_200m, p.Impostos);
        Assert.Equal(46_200m, p.PremioTotal);
        Assert.Contains(p.Passos, x => x.StartsWith("Ajuste de subscrição"));
        var minimo = PremioCalculator.Calcular(20_000m, 0.01m, 0.02m, Fixtures.RegrasPremio);
        Assert.Equal((true, 5_000m), (minimo.MinimoAplicado, minimo.APagar));
        Assert.True(minimo.PremioTotal < 5_000m);
    }

    [Fact]
    public async Task Parametros_SaoOsDoAnexo_EOsAjustesNascemDesligados()
    {
        var r = await Fixtures.RegrasAsync();
        Assert.Equal(Fixtures.Tabela.Niveis.OrderBy(n => (n.Tipo, n.Grau)), r.Tabela.Niveis.OrderBy(n => (n.Tipo, n.Grau)));
        Assert.Equal("1101-0331", r.Periodo(Cultura.Milho, Provincia.Huila)!.Value.Periodo.Chave);
        Assert.Equal("1101-0331", r.Periodo(Cultura.Milho, Provincia.CuanzaSul)!.Value.Periodo.Chave);
        Assert.Equal("1115-0415", r.Periodo(Cultura.Milho, Provincia.IcoloEBengo)!.Value.Periodo.Chave);
        Assert.Contains("calibrar", r.Periodo(Cultura.Milho, Provincia.IcoloEBengo)!.Value.Nota, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(250_000m, r.CustoPorHa(Cultura.Milho));
        Assert.Equal(Fixtures.RegrasPremio, r.Premio(0.30m));
        Assert.Equal(0.30m, r.Lambda(30, false).Valor);
        Assert.Equal(0.40m, r.Lambda(29, false).Valor);
        Assert.Equal(0.40m, r.Lambda(34, true).Valor);
        foreach (var (codigo, valor) in new[] { (CodigosParametros.ReferenciaRaioKm, 20m), (CodigosParametros.AreaToleranciaPct, 20m), (CodigosParametros.VendaFechoDias, 15m),
            (CodigosParametros.AcumulacaoCelulaAoa, 50_000_000m), (CodigosParametros.AcumulacaoRegiaoAoa, 500_000_000m),
            (CodigosParametros.RiscoAnosMin, 20m), (CodigosParametros.RiscoFaltasMaxPct, 10m), (CodigosParametros.RiscoDiferencaPeMaxPct, 30m) })
            Assert.Equal(valor, r.V(codigo));
        var ajustes = ParametrosDeAjuste();
        Assert.Equal(3, ajustes.Count(a => a.Codigo.EndsWith("_ACTIVO")));
        Assert.All(ajustes.Where(a => a.Codigo.EndsWith("_ACTIVO")), a => Assert.Equal(0m, a.Valor));
        Assert.All(ajustes.Where(a => a.Codigo.EndsWith("_FACTOR")), a => Assert.Equal(1m, a.Valor));
    }

    private static List<Domain.Entities.ParametroActuarial> ParametrosDeAjuste() =>
        Fixtures.Parametros().Parametros.Where(p => p.Codigo.StartsWith("AJUSTE_")).ToList();

    // ---- A.5 ----

    [Theory]
    [InlineData(100, null, 0)]
    [InlineData(75, null, 0)]      // exactamente no limite: não paga
    [InlineData(74.9, "Seca ligeira", 25)]
    [InlineData(60, "Seca ligeira", 25)]
    [InlineData(59.9, "Seca moderada", 50)]
    [InlineData(45, "Seca moderada", 50)]
    [InlineData(44.9, "Seca severa", 100)]
    [InlineData(0, "Seca severa", 100)]
    [InlineData(140, null, 0)]
    [InlineData(140.1, "Excesso ligeiro", 25)]
    [InlineData(160.1, "Excesso moderado", 50)]
    [InlineData(180.1, "Excesso severo", 100)]
    public void Tabela_NosLimites(double indice, string? nivel, int pct)
    {
        Assert.Equal(nivel, Fixtures.Tabela.Avaliar((decimal)indice)?.Nome);
        Assert.Equal(pct / 100m, Fixtures.Tabela.Taxa((decimal)indice));
    }

    [Fact]
    public void Tabela_ForaDeOrdem_Recusada_EReduzidaBaixaSoASeca()
    {
        Assert.Equal(TabelaIndice.Invalida, Assert.Throws<ValidacaoException>(() =>
            new TabelaIndice([new(TipoEventoIndice.Seca, 1, 60m, 25m), new(TipoEventoIndice.Seca, 2, 75m, 50m)]).Validar()).Codigo);
        var b = Fixtures.Tabela.ComSecaReduzida(10m);
        Assert.Equal([65m, 50m, 35m], b.Seca.Select(n => n.LimitePct));
        Assert.Equal([140m, 160m, 180m], b.Excesso.Select(n => n.LimitePct));
    }

    // ---- A.2 ----

    private static readonly PeriodoCobertura Huila = new(new DiaMes(11, 1), new DiaMes(3, 31));

    private static Dictionary<DateOnly, decimal> Diaria(int de, int ate, Func<int, decimal> mmPorDia)
    {
        var d = new Dictionary<DateOnly, decimal>();
        foreach (var ano in RiscoCalculator.Anos(Huila, de, ate))
        {
            var (ini, fim) = Huila.Datas(ano);
            for (var x = ini; x <= fim; x = x.AddDays(1)) d[x] = mmPorDia(ano);
        }
        return d;
    }

    [Fact]
    public void Risco_PeriodoQueAtravessaOAno_NormalETaxaPorAno()
    {
        // 1991–2025 com um período que passa o ano dá 34 campanhas. 2000 com 50 % da chuva, 2010 com 30 %.
        var serie = RiscoCalculator.Acumular(Diaria(1991, 2025, a => a switch { 2000 => 2m, 2010 => 1.2m, _ => 4m }), Huila, 1991, 2025, 10m);
        Assert.Equal((34, 1991, 2024), (serie.Count, serie[0].Ano, serie[^1].Ano));
        var r = RiscoCalculator.Calcular(serie, Fixtures.Tabela, 1991, 2020)!;
        Assert.Equal((34, 2, 2010), (r.AnosTotal, r.AnosComPagamento, r.PiorAno.Ano));
        Assert.Equal(Math.Round(1.5m / 34m, 6), Math.Round(r.PerdaEsperada, 6)); // 50 % + 100 %
        Assert.Equal(Math.Round(2m / 34m, 6), Math.Round(r.Frequencia, 6));
        Assert.Equal("Seca severa", r.Anos.Single(a => a.Ano == 2010).Nivel);
    }

    [Fact]
    public void Risco_AnoComFaltas_FicaNulo_OuCompletaSeComSatelite()
    {
        var dados = Diaria(1991, 2025, _ => 4m);
        for (var d = new DateOnly(2005, 12, 1); d <= new DateOnly(2005, 12, 31); d = d.AddDays(1)) dados.Remove(d); // 31 de 151 dias = 20 %
        var sem = RiscoCalculator.Acumular(dados, Huila, 1991, 2025, 10m);
        Assert.Null(sem.Single(a => a.Ano == 2005).Mm); // em falta nunca é zero
        var com = RiscoCalculator.Acumular(dados, Huila, 1991, 2025, 10m, (_, _) => 62m);
        var ano = com.Single(a => a.Ano == 2005);
        Assert.Equal(120 * 4m + 62m, Math.Round(ano.Mm!.Value, 6));
        Assert.True(ano.ComSatelite);
    }

    [Fact]
    public void Consistencia_DiferencaDePE()
    {
        IndicadoresRisco De(Func<int, decimal> f) => RiscoCalculator.Calcular(RiscoCalculator.Acumular(Diaria(1991, 2025, f), Huila, 1991, 2025, 10m), Fixtures.Tabela, 1991, 2020)!;
        var a = De(x => x == 2000 ? 2m : 4m);
        Assert.Equal(0m, RiscoCalculator.DiferencaPct(a, a));
        Assert.Equal(100m, RiscoCalculator.DiferencaPct(a, De(_ => 4m)));
    }

    [Fact]
    public void Periodo_ProximoAVenda_FechaQuinzeDiasAntes()
    {
        Assert.Equal((new DateOnly(2026, 11, 1), new DateOnly(2027, 3, 31)), Huila.ProximoAVenda(new DateOnly(2026, 10, 17), 15));
        Assert.Equal(new DateOnly(2027, 11, 1), Huila.ProximoAVenda(new DateOnly(2026, 10, 18), 15).Inicio);
    }

    // ---- Geometria ----

    private static GeometriaParcela Ler(string g) => GeometriaParcela.Ler(g);

    [Fact]
    public void Geometria_PontoEPoligono_ComArea()
    {
        var ponto = Ler("""{"type":"Point","coordinates":[16.43,-14.12]}""");
        Assert.Equal((-14.12, 16.43, false), (ponto.Latitude, ponto.Longitude, ponto.EhPoligono));
        Assert.Null(ponto.AreaHa);
        // 0,001° × 0,001° perto do equador: 111,2 m de lado, 1,24 ha.
        var q = Ler("""{"type":"Polygon","coordinates":[[[15,0],[15.001,0],[15.001,0.001],[15,0.001],[15,0]]]}""");
        Assert.InRange(q.AreaHa!.Value, 1.22m, 1.25m);
        Assert.Equal(15.0005, q.Longitude, 6);
        Assert.Equal(q.AreaHa, GeometriaParcela.Ler(q.GeoJson).AreaHa);
    }

    [Theory]
    [InlineData("""{"type":"Polygon","coordinates":[[[15,0],[15.001,0.001],[15.001,0],[15,0.001],[15,0]]]}""")] // laço
    [InlineData("""{"type":"Polygon","coordinates":[[[15,0],[15.001,0],[15,0]]]}""")]
    [InlineData("""{"type":"LineString","coordinates":[[15,0],[16,0]]}""")]
    [InlineData("""{"type":"Point","coordinates":["a","b"]}""")]
    [InlineData("""{"type":"Point","coordinates":[16.43]}""")]
    [InlineData("""{}""")]
    [InlineData("isto não é JSON")]
    public void Geometria_Invalida(string g) => Assert.Equal(GeometriaParcela.Invalida, Assert.Throws<ValidacaoException>(() => Ler(g)).Codigo);

    // ---- A.4: um teste por condição ----

    private static readonly FactosSubscricao Tudo = new()
    {
        ClienteIdentificado = true, TemLocalizacao = true, TemPoligono = true, Provincia = Provincia.Huila, TemParametros = true,
        CulturaNome = "Milho", CulturaActiva = true, PctSoloAptoProvincia = 77.4m, AptidaoProvinciaMinPct = 1m, Terreno = new("Boa", 50m, 0.15m, 2026), AptidaoMinPct = 50m, NdviMinimo = 0.15m, TemSegundaFonte = true,
        AreaDeclaradaHa = 2.4m, AreaMedidaHa = 2m, ToleranciaAreaPct = 20m, EstadoRisco = EstadoLocalizacao.Vendavel,
        Hoje = new(2026, 10, 17), PeriodoInicio = new(2026, 11, 1), FechoDias = 15, Capital = 500_000m, AcumuladoCelula = 49_500_000m, LimiteCelula = 50_000_000m,
        AcumuladoRegiao = 499_500_000m, LimiteRegiao = 500_000_000m, TaxaComercialPct = 12m, TaxaMaximaPct = 12m, CondicoesAceites = true, PremioPago = true
    };

    private static void SoFalha(FactosSubscricao f, string codigo, string mensagem)
    {
        var falha = Assert.Single(CondicoesSubscricao.Falhas(CondicoesSubscricao.Avaliar(f)));
        Assert.Equal(codigo, falha.Codigo);
        Assert.Contains(mensagem, falha.Mensagem);
    }

    [Fact]
    public void TudoNoLimite_PodeEmitir() => Assert.All(CondicoesSubscricao.Avaliar(Tudo), c => Assert.True(c.Cumprida, c.Codigo));

    [Fact] public void ClienteSemNif() => SoFalha(Tudo with { ClienteIdentificado = false }, CondicoesSubscricao.Cliente, "NIF");
    [Fact] public void ParcelaSemLocalizacao() => SoFalha(Tudo with { TemLocalizacao = false }, CondicoesSubscricao.Localizacao, "no mapa");
    [Fact] public void ForaDasTresProvincias() => SoFalha(Tudo with { Provincia = null }, CondicoesSubscricao.Provincia, "ainda não chega");
    [Fact] public void CulturaForaDoPiloto() => SoFalha(Tudo with { CulturaNome = "Ginguba", CulturaActiva = false }, CondicoesSubscricao.Cultura, "Ginguba");
    [Fact] public void SoloNaoApto() => SoFalha(Tudo with { Terreno = new("Nao satisfatorio", 49.9m, 0.4m, 2026) }, CondicoesSubscricao.Aptidao, "O solo desta zona não é apto para milho segundo o GGPN");
    [Fact] public void CulturaSemSoloAptoNaProvincia() => SoFalha(Tudo with { PctSoloAptoProvincia = 0m }, CondicoesSubscricao.Aptidao, "0 % do solo é apto para milho");
    [Fact] public void RestosDePoligono_NaoChegamParaVender() => SoFalha(Tudo with { PctSoloAptoProvincia = 0.4m }, CondicoesSubscricao.Aptidao, "só 0,4 % do solo é apto");
    [Fact] public void TerrenoSemVegetacao() => SoFalha(Tudo with { Terreno = new("Boa", 100m, 0.14m, 2026) }, CondicoesSubscricao.Vegetacao, "área construída, água ou solo nu");
    [Fact] public void SoUmPonto_NaoFalhaPelaArea() => Assert.Empty(CondicoesSubscricao.Falhas(CondicoesSubscricao.Avaliar(Tudo with { TemPoligono = false, AreaMedidaHa = null })));

    [Fact]
    public void SemSegundaFonte_OuSemNdvi_NaoEVerificavel_ENaoBloqueia()
    {
        var l = CondicoesSubscricao.Avaliar(Tudo with { TemSegundaFonte = false, Terreno = new("Boa", 100m, null, null) });
        Assert.Empty(CondicoesSubscricao.Falhas(l));
        Assert.Equal((null, "Não verificável (sem segunda fonte)."), (l.Single(c => c.Codigo == CondicoesSubscricao.Revisao).Cumprida, l.Single(c => c.Codigo == CondicoesSubscricao.Revisao).Mensagem));
        Assert.Null(l.Single(c => c.Codigo == CondicoesSubscricao.Vegetacao).Cumprida);
    }
    [Fact] public void CulturaSemParametros() => SoFalha(Tudo with { TemParametros = false }, CondicoesSubscricao.Parametros, "período");
    [Fact] public void AreaDeclaradaAcimaDe120PorCento() => SoFalha(Tudo with { AreaDeclaradaHa = 2.41m }, CondicoesSubscricao.Area, "mede 2 ha");
    [Fact] public void DadosInsuficientes() => SoFalha(Tudo with { EstadoRisco = EstadoLocalizacao.DadosInsuficientes }, CondicoesSubscricao.Dados, "chuva");
    [Fact] public void RevisaoTecnica_BloqueiaAVenda() => SoFalha(Tudo with { EstadoRisco = EstadoLocalizacao.RevisaoTecnica }, CondicoesSubscricao.Revisao, "bloqueada");
    [Fact] public void DepoisDaJanelaDeVendas() => SoFalha(Tudo with { Hoje = new(2026, 10, 18) }, CondicoesSubscricao.Venda, "fecharam");
    [Fact] public void VendasSuspensasPelaNossa() => SoFalha(Tudo with { VendaSuspensa = true }, CondicoesSubscricao.Venda, "suspendeu");
    [Fact] public void TaxaAcimaDe12PorCento() => SoFalha(Tudo with { TaxaComercialPct = 12.01m }, CondicoesSubscricao.Taxa, "alternativas");
    [Fact] public void AcumulacaoDaCelula() => SoFalha(Tudo with { AcumuladoCelula = 49_500_001m }, CondicoesSubscricao.AcumulacaoCelula, "0,05°");
    [Fact] public void AcumulacaoDaRegiao() => SoFalha(Tudo with { AcumuladoRegiao = 499_500_001m }, CondicoesSubscricao.AcumulacaoRegiao, "província");
    [Fact] public void CondicoesPorAceitar() => SoFalha(Tudo with { CondicoesAceites = false }, CondicoesSubscricao.Aceitacao, "aceitar");
    [Fact] public void PremioPorPagar() => SoFalha(Tudo with { PremioPago = false }, CondicoesSubscricao.Pagamento, "prémio");

    [Fact]
    public void Apolice_SoMudaOCicloDeVida()
    {
        Assert.Empty(RegrasApolice.Proibidas(["Estado", "DataActivacao"]));
        Assert.Equal(["Capital", "CondicoesJson"], RegrasApolice.Proibidas(["Capital", "CondicoesJson", "Estado"]));
    }

    [Fact]
    public void CondicoesDaApolice_LeemSeIguaisAoQueSeGravou()
    {
        var c = Fixtures.Condicoes();
        var lido = CondicoesApolice.Ler(c.ToJson())!;
        Assert.Equal(c.ToJson(), lido.ToJson());
        Assert.Equal(270m, lido.Limites.Single(l => l.Nome == "Seca severa").LimiteMm); // 45 % de 600 mm
        Assert.Null(CondicoesApolice.Ler("{}"));
    }
}
