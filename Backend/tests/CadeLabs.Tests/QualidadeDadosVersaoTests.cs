using CadeLabs.Application.Calculators;
using CadeLabs.Application.Demo;
using CadeLabs.Application.Services;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Tests;

public class QualidadeDadosVersaoTests
{
    private static readonly DateOnly Sementeira = new(2026, 8, 1);
    private static readonly DateOnly Hoje = Sementeira.AddDays(61);

    /// <summary>Floração com 21 de 30 dias (70%), incluindo o último dia.</summary>
    private static List<(DateOnly, decimal)> Floracao70Porcento()
    {
        var fase2 = Fixtures.Milho().Fases[1];
        return Enumerable.Range(0, 30).Where(i => i < 20 || i == 29)
            .Select(i => (Sementeira.AddDays(fase2.DiaInicio + i), RoteirosChuva.Fase2CenarioB[i])).ToList();
    }

    [Fact]
    public void MinimoDaVersao_80_Suspende_E_60_Fecha()
    {
        var produto = Fixtures.Milho();
        var fase2 = produto.Fases[1];

        produto.MinimoCoberturaDadosPercentual = 0.80m;
        var r80 = IndemnizacaoCalculator.AvaliarFase(fase2, 500_000m, Sementeira, Floracao70Porcento(), Hoje, "X", produto.MinimoCoberturaDadosPercentual);
        Assert.Equal(EstadoAvaliacaoFase.SuspensaDadosInsuficientes, r80.Estado);
        Assert.Contains("(< 80%)", r80.PassoResumo);

        produto.MinimoCoberturaDadosPercentual = 0.60m;
        var r60 = IndemnizacaoCalculator.AvaliarFase(fase2, 500_000m, Sementeira, Floracao70Porcento(), Hoje, "X", produto.MinimoCoberturaDadosPercentual);
        Assert.Equal(EstadoAvaliacaoFase.Fechada, r60.Estado);
        Assert.Contains("≥ 60%", r60.Passos[0]);
    }

    [Fact]
    public void ImpactoParametros_SoContaFasesFechadas()
    {
        var produto = Fixtures.Milho();
        var leituras = Floracao70Porcento();
        var r = ImpactoParametrosCalculator.Comparar(produto.Fases, 0.80m, produto.Fases, 0.60m, 500_000m, Sementeira, leituras, Hoje);
        Assert.Equal(0m, r.ValorActual); // com 80% a floração fica suspensa → 0 (não decidida)
        Assert.Equal(EstadoAvaliacaoFase.Fechada, r.Proposto.Fases[1].Estado);
    }

    [Theory]
    [InlineData(40, 30)]
    [InlineData(45, 25)]
    [InlineData(20, 10)]
    [InlineData(7, 30)]
    public void SerieDaDemo_SomaExactamenteOTotal(int total, int dias)
    {
        var serie = DemoService.SerieComTotal(total, dias);
        Assert.Equal(dias, serie.Count);
        Assert.Equal(total, serie.Sum());
        Assert.All(serie, v => Assert.True(v >= 0));
    }
}
