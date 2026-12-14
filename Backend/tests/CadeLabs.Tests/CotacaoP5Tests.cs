using CadeLabs.Application.Configuracao;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.Services;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.ValueObjects;

namespace CadeLabs.Tests;

/// <summary>Cotação com unidades de área, consórcio de culturas, fonte de chuva (estação/grelha) e época chuvosa.</summary>
public class CotacaoP5Tests
{
    // 20/11/2026: dentro da época chuvosa de todas as regiões; adesão 5 dias depois.
    private static readonly DateOnly Sementeira = new(2026, 11, 20);
    private const double LatLubango = -14.9177, LonLubango = 13.4925;

    private sealed class Cenario
    {
        public readonly ParcelaRepositorioFalso Parcelas = new();
        public readonly ParcelaCulturaRepositorioFalso Culturas = new();
        public readonly FazendaRepositorioFalso Fazendas = new();
        public readonly ProdutoRepositorioFalso Produtos = new();
        public readonly EstacaoRepositorioFalso Estacoes = new();
        public readonly OpcoesCobertura Opcoes = new();
        public readonly RelogioFixo Relogio = new(Sementeira.AddDays(5));

        public Cenario()
        {
            Produtos.Produtos.Add(Fixtures.Milho());
            Estacoes.Estacoes.Add(new EstacaoMeteorologica
            {
                Nome = "INAMET Lubango", Provincia = Provincia.Huila, Latitude = LatLubango, Longitude = LonLubango, Fonte = OrigemDados.Inamet
            });
        }

        public CotacaoService Servico() => new(Parcelas, Culturas, Fazendas, Produtos, Estacoes,
            new FonteChuvaService(Estacoes, Opcoes), new ElegibilidadeService(Relogio), Opcoes, Relogio);

        public Parcela NovaParcela(decimal valor, UnidadeArea unidade, Provincia provincia = Provincia.Huila,
            double? lat = LatLubango + 0.05, double? lon = LonLubango, Cultura cultura = Cultura.Milho)
        {
            var area = Area.De(valor, unidade);
            var fazenda = new Fazenda
            {
                Nome = "F", AreaHectares = 10_000m,
                Localizacao = new Localizacao { Provincia = provincia, Municipio = "M", Latitude = lat, Longitude = lon }
            };
            Fazendas.Fazendas.Add(fazenda);
            var parcela = new Parcela
            {
                Nome = "P", FazendaId = fazenda.Id, Cultura = cultura,
                AreaHectares = area.Hectares, AreaUnidade = area.Unidade, AreaValorOriginal = area.Valor
            };
            Parcelas.Parcelas.Add(parcela);
            return parcela;
        }
    }

    [Fact]
    public async Task MesmaCotacao_Para2ha_20000m2_E_0_02km2()
    {
        var c = new Cenario();
        var premios = new List<decimal>();
        foreach (var (v, u) in new[] { (2m, UnidadeArea.Ha), (20_000m, UnidadeArea.M2), (0.02m, UnidadeArea.Km2) })
        {
            var p = c.NovaParcela(v, u);
            var r = await c.Servico().CreateAsync(new CreateCotacaoRequest(p.Id, Sementeira, null), CancellationToken.None);
            Assert.True(r.Elegivel, string.Join(" ", r.MotivosRecusa));
            Assert.Equal(500_000m, r.Capital);
            Assert.Equal(2m, r.AreaSeguradaHa);
            premios.Add(r.Premio!.Total);
        }
        Assert.All(premios, p => Assert.Equal(27_686.40m, p));
    }

    [Fact]
    public async Task ParcelaA8kmDaEstacao_UsaEstacao()
    {
        var c = new Cenario();
        // 0,072° de latitude ≈ 8 km
        var p = c.NovaParcela(2m, UnidadeArea.Ha, lat: LatLubango + 0.072, lon: LonLubango);
        var r = await c.Servico().CreateAsync(new CreateCotacaoRequest(p.Id, Sementeira, null), CancellationToken.None);

        Assert.Equal("ESTACAO", r.FonteChuva!.Tipo);
        Assert.InRange(r.FonteChuva.DistanciaKm, 7.5, 8.5);
        Assert.Contains("estação INAMET Lubango, a 8 km", r.AvisoRiscoBase);
        Assert.Equal("exacta", r.FonteChuva.Precisao);
    }

    [Fact]
    public async Task ProvinciaSemEstacao_UsaGrelhaChirps_ENaoRecusa()
    {
        var c = new Cenario();
        var p = c.NovaParcela(2m, UnidadeArea.Ha, Provincia.Cuando, lat: -15.5, lon: 20.0);
        var r = await c.Servico().CreateAsync(new CreateCotacaoRequest(p.Id, Sementeira, null), CancellationToken.None);

        Assert.True(r.Elegivel, string.Join(" ", r.MotivosRecusa));
        Assert.Equal("CHIRPS_GRADE", r.FonteChuva!.Tipo);
        Assert.Equal("CHIRPS:-15.475:20.025", r.FonteChuva.Codigo);
        Assert.Null(r.FonteChuva.Id); // a célula só é criada ao contratar
        Assert.Contains("grelha de satélite CHIRPS, célula de cerca de 5 km", r.AvisoRiscoBase);
        Assert.Equal("R7", r.Regiao!.Codigo);
    }

    [Fact]
    public async Task SemCoordenadas_UsaCentroDaProvincia_PrecisaoAproximada()
    {
        var c = new Cenario();
        var p = c.NovaParcela(2m, UnidadeArea.Ha, Provincia.Huila, lat: null, lon: null);
        var r = await c.Servico().CreateAsync(new CreateCotacaoRequest(p.Id, Sementeira, null), CancellationToken.None);

        Assert.Equal("aproximada", r.FonteChuva!.Precisao);
        Assert.Contains("centro da província", r.AvisoRiscoBase);
    }

    [Fact]
    public async Task SemEstacaoNemGrelha_Recusa()
    {
        var c = new Cenario();
        c.Opcoes.GrelhaChirpsActiva = false;
        var p = c.NovaParcela(2m, UnidadeArea.Ha, Provincia.Cuando, lat: -15.5, lon: 20.0);
        var r = await c.Servico().CreateAsync(new CreateCotacaoRequest(p.Id, Sementeira, null), CancellationToken.None);

        Assert.False(r.Elegivel);
        Assert.Null(r.FonteChuva);
        Assert.Contains(r.MotivosRecusa, m => m.Contains("Não conseguimos medir a chuva da sua lavra (Cuando)"));
    }

    [Fact]
    public async Task Consorcio_CapitalEAreaPelaPercentagem()
    {
        var c = new Cenario();
        c.Produtos.Produtos.Add(new ProdutoSeguro
        {
            Nome = "[DEMO] Seguro Feijão", Cultura = Cultura.Feijao, TaxaPremio = 0.045m, MargemPercentual = 0.28m, ImpostoPercentual = 0.03m,
            CapitalPorHectare = 180_000m, PrazoAdesaoDiasAposSementeira = 15, Activo = true, Fases = Fixtures.Milho().Fases
        });
        var p = c.NovaParcela(2.5m, UnidadeArea.Km2); // 250 ha
        var milho = new ParcelaCultura { ParcelaId = p.Id, Cultura = Cultura.Milho, Campanha = "2026/2027", PercentagemArea = 60m };
        var feijao = new ParcelaCultura { ParcelaId = p.Id, Cultura = Cultura.Feijao, Campanha = "2026/2027", PercentagemArea = 40m };
        c.Culturas.Itens.AddRange([milho, feijao]);

        var rf = await c.Servico().CreateAsync(new CreateCotacaoRequest(p.Id, Sementeira, null, feijao.Id), CancellationToken.None);
        Assert.Equal(Cultura.Feijao, rf.Cultura);
        Assert.Equal(100m, rf.AreaSeguradaHa);                    // 250 × 40%
        Assert.Equal(18_000_000m, rf.Capital);                    // 100 ha × 180 000
        Assert.Equal("km2", rf.AreaSegurada!.Unidade);
        Assert.Equal("1 km² = 100 ha", rf.AreaSegurada.Texto);

        var rm = await c.Servico().CreateAsync(new CreateCotacaoRequest(p.Id, Sementeira, null, Cultura: Cultura.Milho), CancellationToken.None);
        Assert.Equal(150m, rm.AreaSeguradaHa);
        Assert.Equal(37_500_000m, rm.Capital);
    }

    [Fact]
    public async Task CulturaDeOutraCampanha_Recusa()
    {
        var c = new Cenario();
        var p = c.NovaParcela(2m, UnidadeArea.Ha);
        var antiga = new ParcelaCultura { ParcelaId = p.Id, Cultura = Cultura.Milho, Campanha = "2025/2026", PercentagemArea = 100m };
        c.Culturas.Itens.Add(antiga);
        await Assert.ThrowsAsync<DomainException>(() =>
            c.Servico().CreateAsync(new CreateCotacaoRequest(p.Id, Sementeira, null, antiga.Id), CancellationToken.None));
    }

    [Fact]
    public async Task SementeiraForaDaEpocaChuvosa_RecusaComDatas()
    {
        var c = new Cenario();
        var julho = new DateOnly(2026, 7, 10);
        var relogio = new RelogioFixo(julho.AddDays(2));
        var p = c.NovaParcela(2m, UnidadeArea.Ha);
        var servico = new CotacaoService(c.Parcelas, c.Culturas, c.Fazendas, c.Produtos, c.Estacoes,
            new FonteChuvaService(c.Estacoes, c.Opcoes), new ElegibilidadeService(relogio), c.Opcoes, relogio);

        var r = await servico.CreateAsync(new CreateCotacaoRequest(p.Id, julho, null), CancellationToken.None);

        Assert.False(r.Elegivel);
        var motivo = Assert.Single(r.MotivosRecusa);
        // Huíla → região R6 Centro-Sul (16/Set a 13/Mai), tolerância 15 dias
        Assert.Contains("A sementeira a 10/07/2026 está fora da época chuvosa da região Centro-Sul (R6)", motivo);
        Assert.Contains("16/09/2026 a 13/05/2027", motivo);
    }
}
