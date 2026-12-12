using CadeLabs.Application.Calculators;
using CadeLabs.Application.Demo;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Tests;

public class IndiceChuvaCalculatorTests
{
    private static readonly DateOnly Sementeira = new(2026, 10, 13);
    private static readonly DateOnly Hoje = Sementeira.AddDays(60);
    private const decimal Capital = 500_000m;

    private static readonly FaseCobertura Fase1 = new() { Nome = "Fase 1 · Estabelecimento", DiaInicio = 0, DiaFim = 29, PesoCapital = 0.40m, GatilhoMm = 60m, SaidaMm = 20m };
    private static readonly FaseCobertura Fase2 = new() { Nome = "Fase 2 · Floração", DiaInicio = 30, DiaFim = 59, PesoCapital = 0.60m, GatilhoMm = 90m, SaidaMm = 30m };

    private static IEnumerable<(DateOnly, decimal)> Leituras(FaseCobertura fase, IReadOnlyList<decimal> mm) =>
        mm.Select((v, i) => (Sementeira.AddDays(fase.DiaInicio + i), v));

    private static IEnumerable<(DateOnly, decimal)> Constante(FaseCobertura fase, decimal total) =>
        Leituras(fase, Enumerable.Range(0, 30).Select(i => i == 0 ? total : 0m).ToList());

    [Fact]
    public void RoteirosDaDemo_SomamOsValoresCombinados()
    {
        Assert.Equal(30, RoteirosChuva.Fase1.Count);
        Assert.Equal(30, RoteirosChuva.Fase2CenarioA.Count);
        Assert.Equal(30, RoteirosChuva.Fase2CenarioB.Count);
        Assert.Equal(74m, RoteirosChuva.Fase1.Sum());
        Assert.Equal(44m, RoteirosChuva.Fase2CenarioA.Sum());
        Assert.Equal(118m, RoteirosChuva.Fase2CenarioB.Sum());
    }

    [Fact]
    public void CenarioA_Fase2Com44mm_Paga230000()
    {
        var r = IndiceChuvaCalculator.Avaliar(Fase2, Capital, Sementeira, Leituras(Fase2, RoteirosChuva.Fase2CenarioA), Hoje, "INAMET Lubango");

        Assert.Equal(EstadoAvaliacaoFase.Fechada, r.Estado);
        Assert.Equal(44m, r.AcumuladoMm);
        Assert.Equal(0.7667m, r.Severidade);
        Assert.Equal(230_000m, r.ValorCalculado);
        Assert.Equal(300_000m, r.ValorMaximo);
        Assert.Equal("Choveu 44 mm (44 litros por metro quadrado), abaixo do gatilho de 90 mm. Recebe 230 000 AOA.", r.Explicacao);
        Assert.Contains("Severidade = (90 − 44) ÷ (90 − 30) = 46 ÷ 60 = 76,67%", r.Passos);
        Assert.Contains("Valor = capital 500 000 × peso 60% × severidade 76,67% = 230 000 AOA", r.Passos);
    }

    [Fact]
    public void Fase1Com74mm_SemPerda()
    {
        var r = IndiceChuvaCalculator.Avaliar(Fase1, Capital, Sementeira, Leituras(Fase1, RoteirosChuva.Fase1), Hoje, "INAMET Lubango");

        Assert.Equal(EstadoAvaliacaoFase.Fechada, r.Estado);
        Assert.Equal(0m, r.ValorCalculado);
        Assert.Equal("Choveu 74 mm (74 litros por metro quadrado), acima do gatilho de 60 mm, sem perda indemnizável.", r.Explicacao);
    }

    [Fact]
    public void CenarioB_Fase2Com118mm_SemIndemnizacao()
    {
        var r = IndiceChuvaCalculator.Avaliar(Fase2, Capital, Sementeira, Leituras(Fase2, RoteirosChuva.Fase2CenarioB), Hoje, "INAMET Lubango");
        Assert.Equal(0m, r.ValorCalculado);
        Assert.Equal(0m, r.Severidade);
    }

    [Theory]
    [InlineData(30, 300_000)]   // igual à saída → máximo
    [InlineData(10, 300_000)]   // abaixo da saída → máximo
    [InlineData(90, 0)]         // igual ao gatilho → nada
    [InlineData(60, 150_000)]   // meio caminho
    public void Limites(decimal acumulado, decimal esperado)
    {
        var r = IndiceChuvaCalculator.Avaliar(Fase2, Capital, Sementeira, Constante(Fase2, acumulado), Hoje, "X");
        Assert.Equal(esperado, r.ValorCalculado);
    }

    [Fact]
    public void FaseIncompleta_FicaEmObservacaoComValorZero()
    {
        var parcial = Leituras(Fase2, RoteirosChuva.Fase2CenarioA).Take(10);
        var r = IndiceChuvaCalculator.Avaliar(Fase2, Capital, Sementeira, parcial, Hoje, "X");

        Assert.Equal(EstadoAvaliacaoFase.EmObservacao, r.Estado);
        Assert.Equal(10, r.DiasComDados);
        Assert.Equal(0m, r.ValorCalculado);
        Assert.EndsWith("(provisório: a fase ainda não fechou)", r.Passos[^1]);
    }

    [Fact]
    public void FaltamDadosMuitoDepoisDoFim_Suspensa()
    {
        var parcial = Leituras(Fase2, RoteirosChuva.Fase2CenarioA).Take(20);
        var depois = Sementeira.AddDays(Fase2.DiaFim + IndiceChuvaCalculator.ToleranciaDiasDados + 1);
        var r = IndiceChuvaCalculator.Avaliar(Fase2, Capital, Sementeira, parcial, depois, "INAMET Lubango");

        Assert.Equal(EstadoAvaliacaoFase.SuspensaDadosInsuficientes, r.Estado);
        Assert.StartsWith("Decisão suspensa: faltam dados de 10 dias", r.Explicacao);
    }

    [Fact]
    public void LeiturasForaDaJanela_SaoIgnoradas()
    {
        var todas = Leituras(Fase1, RoteirosChuva.Fase1).Concat(Leituras(Fase2, RoteirosChuva.Fase2CenarioA));
        var r = IndiceChuvaCalculator.Avaliar(Fase2, Capital, Sementeira, todas, Hoje, "X");
        Assert.Equal(44m, r.AcumuladoMm);
    }

    [Fact]
    public void DecimaisEmMmELitrosUsamOMesmoFormato()
    {
        var r = IndiceChuvaCalculator.Avaliar(Fase2, Capital, Sementeira, Constante(Fase2, 12.5m).Take(1), Hoje.AddDays(-30), "X");
        Assert.Contains("12,5 mm (12,5 litros por metro quadrado)", r.Explicacao);
    }
}
