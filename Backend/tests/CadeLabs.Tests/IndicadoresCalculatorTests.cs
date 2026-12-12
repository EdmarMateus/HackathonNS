using CadeLabs.Application.Calculators;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Tests;

public class IndicadoresCalculatorTests
{
    private static readonly DateOnly Hoje = new(2026, 12, 12);
    private static readonly Guid Ana = Guid.NewGuid(), Paulo = Guid.NewGuid(), Rosa = Guid.NewGuid();

    private static ApoliceIndicador A(Guid agricultor, Guid fazenda, EstadoApolice estado, decimal premio, Provincia p = Provincia.Huila,
        decimal capital = 500_000m, bool recebido = true, Guid? id = null) =>
        new(id ?? Guid.NewGuid(), agricultor, fazenda, Guid.NewGuid(), p, estado, capital, premio, recebido);

    private static DadosIndicadores Dados(out Guid encerradaComValor)
    {
        var fazendaAna1 = Guid.NewGuid();
        var fazendaAna2 = Guid.NewGuid();
        encerradaComValor = Guid.NewGuid();
        var apolices = new List<ApoliceIndicador>
        {
            // Ana: 3 apólices em 2 fazendas → conta como UMA pessoa
            A(Ana, fazendaAna1, EstadoApolice.Activa, 10_000m),
            A(Ana, fazendaAna1, EstadoApolice.Encerrada, 10_000m, id: encerradaComValor),
            A(Ana, fazendaAna2, EstadoApolice.AguardaPagamento, 10_000m, recebido: false),
            A(Paulo, Guid.NewGuid(), EstadoApolice.Encerrada, 10_000m, Provincia.Huambo),
            A(Rosa, Guid.NewGuid(), EstadoApolice.Recusada, 0m, recebido: false) // recusada: fora da carteira
        };
        var indemnizacoes = new List<IndemnizacaoIndicador>
        {
            new(encerradaComValor, Provincia.Huila, EstadoIndemnizacao.Autorizada, 15_000m),
            new(apolices[3].ApoliceId, Provincia.Huambo, EstadoIndemnizacao.SemDireito, 0m)
        };
        var estacoes = new List<EstacaoIndicador>
        {
            new(Guid.NewGuid(), "INAMET Lubango", Provincia.Huila, Hoje.AddDays(-1), 30),
            new(Guid.NewGuid(), "INAMET Huambo", Provincia.Huambo, Hoje.AddDays(-5), 20),
            new(Guid.NewGuid(), "INAMET Sumbe", Provincia.CuanzaSul, null, 0)
        };
        return new DadosIndicadores(apolices, indemnizacoes, estacoes, 1, new Dictionary<TipoCaso, int> { [TipoCaso.DadosInsuficientes] = 2 });
    }

    [Fact]
    public void AgricultoresUnicos_ContaPessoas_NaoFazendas()
    {
        var r = IndicadoresCalculator.Calcular(Dados(out _), null, Hoje);
        Assert.Equal(2, r.Carteira.AgricultoresUnicos); // Ana e Paulo (Rosa foi recusada)
        Assert.Equal(3, r.Carteira.Fazendas);
        Assert.Equal(4, r.Carteira.Parcelas);
        Assert.Equal(1, r.Carteira.ApolicesPorEstado["Recusada"]);
    }

    [Fact]
    public void Sinistralidade_IndemnizacoesSobrePremiosEmitidos_SemMisturar()
    {
        var r = IndicadoresCalculator.Calcular(Dados(out _), null, Hoje);
        Assert.Equal(40_000m, r.Carteira.PremiosEmitidos);           // aguarda pagamento + activa + 2 encerradas
        Assert.Equal(30_000m, r.Carteira.PremiosRecebidosSimulados); // a que aguarda pagamento ainda não pagou
        Assert.Equal(15_000m, r.Sinistros.IndemnizacoesCalculadas);  // SemDireito (0) não entra
        Assert.Equal(0.375m, r.Sinistros.Sinistralidade);            // 15 000 ÷ 40 000
        Assert.Equal(15_000m, r.Sinistros.Autorizadas);
        Assert.Equal(500_000m, r.Carteira.CapitalSegurado);          // só a activa
    }

    [Fact]
    public void TaxaIndemnizacao_ComValorSobreAvaliadas()
    {
        var r = IndicadoresCalculator.Calcular(Dados(out _), null, Hoje);
        Assert.Equal(2, r.Sinistros.ApolicesAvaliadas);
        Assert.Equal(1, r.Sinistros.ApolicesComIndemnizacao);
        Assert.Equal(0.5m, r.Sinistros.TaxaIndemnizacao);
    }

    [Fact]
    public void SemPremios_NemAvaliadas_DevolveNulos()
    {
        var r = IndicadoresCalculator.Calcular(new DadosIndicadores([], [], [], 0, new Dictionary<TipoCaso, int>()), Provincia.Huila, Hoje);
        Assert.Null(r.Sinistros.Sinistralidade);
        Assert.Null(r.Sinistros.TaxaIndemnizacao);
        Assert.Equal("Huíla", r.Referencia.ProvinciaNome);
    }

    [Fact]
    public void QualidadeDasEstacoes_Casos_E_PorProvincia()
    {
        var r = IndicadoresCalculator.Calcular(Dados(out _), null, Hoje);
        Assert.Equal(["Boa", "Fraca", "SemDados"], r.Clima.Estacoes.Select(e => e.Qualidade));
        Assert.Equal(1, r.Clima.AlertasGgpenActivos);
        Assert.Equal(2, r.Casos.Abertos);
        var huila = r.PorProvincia.Single(p => p.Provincia == "Huila");
        Assert.Equal(1, huila.Agricultores);
        Assert.Equal(3, huila.Apolices);
        Assert.Equal(15_000m, huila.Indemnizacoes);
        Assert.Equal("Insuficiente", IndicadoresCalculator.Qualidade(10, 30));
    }
}
