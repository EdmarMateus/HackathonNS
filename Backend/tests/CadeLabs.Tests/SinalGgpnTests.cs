using CadeLabs.Application.Calculators;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Parametros;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Regras;
using CadeLabs.Infrastructure.Persistence.Seed;

namespace CadeLabs.Tests;

/// <summary>Sinal GGPN (A.5), cobertura só de seca (A.3) e parâmetros das culturas do piloto.</summary>
public class SinalGgpnTests
{
    private static readonly LimiaresSinalGgpn L = new(-1m, 1m, 75m, 140m, 0.30m);
    private static LeituraGgpn Spi(decimal v, int ano = 2027, int mes = 2) => new(IndicadorGgpn.Spi3, ano, mes, v);
    private static LeituraGgpn Ndvi(decimal v) => new(IndicadorGgpn.Ndvi, 2027, 2, v);

    [Fact]
    public void ComparaComONivelDoInamet()
    {
        static EstadoSinalGgpn E(TipoEventoIndice? t, params LeituraGgpn[] l) => SinalGgpnCalculator.Avaliar(t, l, L).Estado;
        Assert.Equal(EstadoSinalGgpn.Concorda, E(TipoEventoIndice.Seca, Spi(-1.01m)));
        Assert.Equal(EstadoSinalGgpn.NaoConcorda, E(TipoEventoIndice.Seca, Spi(-1m))); // o limite fica do lado sem evento
        Assert.Equal(EstadoSinalGgpn.Concorda, E(TipoEventoIndice.Seca, Spi(0m), Ndvi(0.29m)));
        Assert.Equal(EstadoSinalGgpn.Concorda, E(TipoEventoIndice.Excesso, Spi(1.2m)));
        Assert.Equal(EstadoSinalGgpn.NaoConcorda, E(null, Spi(-1.5m)));
        Assert.Equal(EstadoSinalGgpn.Concorda, E(null, Spi(0.2m), Ndvi(0.5m)));
        Assert.Equal(EstadoSinalGgpn.SemDados, E(TipoEventoIndice.Seca));
        Assert.Equal(EstadoSinalGgpn.SemDados, E(TipoEventoIndice.Excesso, Ndvi(0.5m))); // o NDVI não diz se choveu demais
    }

    [Fact]
    public void SoContamAsLeiturasDoPeriodoDaApolice()
    {
        DateOnly ini = new(2026, 11, 1), fim = new(2027, 3, 31);
        LeituraGgpn[] todas = [Spi(-2m, 2026, 10), Spi(-2m, 2026, 12), Spi(0.5m, 2027, 1), Spi(0.7m, 2027, 3), Spi(3m, 2027, 4)];
        Assert.Equal(0.7m, Assert.Single(SinalGgpnCalculator.DoPeriodo(todas, ini, fim)).Valor);
        Assert.Equal(0.5m, Assert.Single(SinalGgpnCalculator.DoPeriodo(todas, ini, new(2027, 2, 15))).Valor);
        Assert.Empty(SinalGgpnCalculator.DoPeriodo(todas, ini, new(2026, 12, 31))); // os 3 meses de Dezembro começam antes do período
    }

    [Fact]
    public void NaoConcorda_VaiAoOperador_SemMudarOValor()
    {
        EntradasSinistro E(SinalGgpn? s) => new(500_000m, 0m, 0m, 300m, 600m, Fixtures.Tabela.Niveis, 50m, "CHIRPS", 10m, 5m, 1_000_000m,
            new(true, true, null, true, true) { Sinal = s });
        var antigo = SinistroCalculator.Avaliar(E(null));
        Assert.Equal(EstadoEventoSinistro.Aprovado, antigo.Estado);
        Assert.Equal(EstadoEventoSinistro.Aprovado, SinistroCalculator.Avaliar(E(new(EstadoSinalGgpn.SemDados, "x"))).Estado);
        var nao = SinistroCalculator.Avaliar(E(new(EstadoSinalGgpn.NaoConcorda, "SPI-3 0,50")));
        Assert.Equal((EstadoEventoSinistro.EmRevisao, antigo.Valor), (nao.Estado, nao.Valor));
        Assert.Contains(nao.Motivos, m => m.Contains("SPI-3"));
        // Sem evento pelo INAMET, mas o GGPN vê seca: também vai ao Operador.
        Assert.Equal(EstadoEventoSinistro.EmRevisao, SinistroCalculator.Avaliar(E(new(EstadoSinalGgpn.NaoConcorda, "x")) with { ChuvaMm = 600m, ConfirmacaoIndicePct = 100m }).Estado);
    }

    [Fact]
    public void TabelaSoSeca_NaoPagaExcesso_EATabelaSemSecaContinuaInvalida()
    {
        var t = Fixtures.Tabela.SoSeca();
        Assert.Null(t.Avaliar(300m));
        Assert.Equal(Fixtures.Tabela.Avaliar(40m), t.Avaliar(40m));
        Assert.Throws<ValidacaoException>(() => new TabelaIndice([.. Fixtures.Tabela.Excesso]).Validar());
    }

    [Fact]
    public void Periodo_EInicioDasChuvasMaisSementeiraMaisCiclo_EOMilhoDaODoAnexo()
    {
        var p = ParametrosActuariaisSeed.AnexoA.ToDictionary(x => x.Codigo, x => x.Valor);
        foreach (var c in CatalogoCulturas.Suportadas)
            foreach (var prov in new[] { Provincia.Huila, Provincia.CuanzaSul })
            {
                var ciclo = CodigosParametros.Fases.Sum(f => p[CodigosParametros.FaseDias(c, f)]);
                var fim = new DateOnly(2025, 11, 1).AddDays((int)(p[CodigosParametros.JanelaSementeiraDias] + ciclo));
                Assert.Equal((1101m, (decimal)(fim.Month * 100 + fim.Day)), (p[CodigosParametros.PeriodoInicio(c, prov)], p[CodigosParametros.PeriodoFim(c, prov)]));
            }
    }
}
