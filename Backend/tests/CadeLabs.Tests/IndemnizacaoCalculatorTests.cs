using CadeLabs.Application.Calculators;
using CadeLabs.Application.Demo;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Tests;

public class IndemnizacaoCalculatorTests
{
    private static readonly DateOnly Sementeira = new(2026, 10, 13);
    private static readonly DateOnly Hoje = Sementeira.AddDays(60);
    private const decimal Capital = 500_000m;

    private static readonly FaseCobertura Fase1 = new() { Nome = "Fase 1", DiaInicio = 0, DiaFim = 29, PesoCapital = 0.40m, GatilhoMm = 60m, SaidaMm = 20m };
    private static readonly FaseCobertura Fase2 = new() { Nome = "Fase 2", DiaInicio = 30, DiaFim = 59, PesoCapital = 0.60m, GatilhoMm = 90m, SaidaMm = 30m };

    private static List<(DateOnly, decimal)> Serie(FaseCobertura fase, IReadOnlyList<decimal> mm) =>
        mm.Select((v, i) => (Sementeira.AddDays(fase.DiaInicio + i), v)).ToList();

    /// <summary>30 dias de leituras somando <paramref name="total"/> (tudo no 1.º dia).</summary>
    private static List<(DateOnly, decimal)> Total(FaseCobertura fase, decimal total) =>
        Serie(fase, Enumerable.Range(0, 30).Select(i => i == 0 ? total : 0m).ToList());

    private static List<(DateOnly, decimal)> SerieB112 => Serie(Fase2, RoteirosChuva.Fase2CenarioB);

    [Fact]
    public void RoteirosDaDemo_SomamOsValoresCombinados()
    {
        Assert.All([RoteirosChuva.Fase1, RoteirosChuva.Fase2CenarioA, RoteirosChuva.Fase2CenarioB], r => Assert.Equal(30, r.Count));
        Assert.Equal(74m, RoteirosChuva.Fase1.Sum());
        Assert.Equal(44m, RoteirosChuva.Fase2CenarioA.Sum());
        Assert.Equal(112m, RoteirosChuva.Fase2CenarioB.Sum());
    }

    [Fact]
    public void CenarioA_74e44mm_Total230000()
    {
        var leituras = Serie(Fase1, RoteirosChuva.Fase1).Concat(Serie(Fase2, RoteirosChuva.Fase2CenarioA)).ToList();
        var r = IndemnizacaoCalculator.Calcular([Fase1, Fase2], Capital, Sementeira, leituras, Hoje, "INAMET Lubango");

        Assert.True(r.Decidida);
        Assert.Equal(230_000m, r.Total);
        Assert.Equal(0m, r.Fases[0].ValorCalculado);
        Assert.Equal(230_000m, r.Fases[1].ValorCalculado);
        Assert.Equal(0.7667m, r.Fases[1].Severidade);
        Assert.Equal("Fase 2: choveu 44 mm; gatilho 90, saída 30 → severidade (90−44)/(90−30)=0,77 → 500 000 × 60% × 0,77 = 230 000 AOA",
            r.Fases[1].PassoResumo);
        Assert.Equal("Choveu 44 mm em 30 dias — 44 litros por metro quadrado. Para esta fase precisávamos de pelo menos 90 mm: choveu menos de metade. " +
                     "Por isso recebe 230 000 AOA desta fase.", r.Fases[1].MensagemSimples);
        Assert.Equal("Total: 0 + 230 000 = 230 000 AOA", r.Passos[^1]);
    }

    [Fact]
    public void CenarioA_Fase1_ExplicacaoDosAjustes()
    {
        var r = IndemnizacaoCalculator.AvaliarFase(Fase1, Capital, Sementeira, Serie(Fase1, RoteirosChuva.Fase1), Hoje, "X");
        Assert.Equal("Choveu 74 mm (74 litros por metro quadrado), acima do gatilho de 60 mm, sem perda indemnizável.", r.Explicacao);
    }

    [Fact]
    public void CenarioB_Fase2Com112mm_Zero()
    {
        var leituras = Serie(Fase1, RoteirosChuva.Fase1).Concat(SerieB112).ToList();
        var r = IndemnizacaoCalculator.Calcular([Fase1, Fase2], Capital, Sementeira, leituras, Hoje, "X");

        Assert.True(r.Decidida);
        Assert.Equal(0m, r.Total);
        Assert.Equal(112m, r.Fases[1].AcumuladoMm);
        Assert.Equal(0m, r.Fases[1].Severidade);
        Assert.Contains("choveu o suficiente", r.Fases[1].MensagemSimples);
    }

    [Fact]
    public void PExactamenteNoGatilho_SeveridadeZero()
    {
        var r = IndemnizacaoCalculator.AvaliarFase(Fase2, Capital, Sementeira, Total(Fase2, 90m), Hoje, "X");
        Assert.Equal(0m, r.Severidade);
        Assert.Equal(0m, r.ValorCalculado);
        Assert.Contains("igual ao gatilho", r.Explicacao);
    }

    [Theory]
    [InlineData(30)]  // igual à saída
    [InlineData(5)]   // abaixo da saída
    public void PNaSaidaOuAbaixo_SeveridadeUm_ValorMaximo(decimal p)
    {
        var r = IndemnizacaoCalculator.AvaliarFase(Fase2, Capital, Sementeira, Total(Fase2, p), Hoje, "X");
        Assert.Equal(1m, r.Severidade);
        Assert.Equal(300_000m, r.ValorCalculado);
    }

    [Fact]
    public void FaseSemDados_JanelaAinda_EmObservacao_SemValor()
    {
        var r = IndemnizacaoCalculator.AvaliarFase(Fase2, Capital, Sementeira, [], Sementeira.AddDays(Fase2.DiaFim), "X");

        Assert.Equal(EstadoAvaliacaoFase.EmObservacao, r.Estado);
        Assert.Null(r.ValorCalculado);
        Assert.Equal(0, r.DiasComDados);
    }

    [Fact]
    public void FaseSemDados_MuitoDepoisDoFim_Suspensa_SemValor()
    {
        var depois = Sementeira.AddDays(Fase2.DiaFim + IndemnizacaoCalculator.ToleranciaDiasDados + 1);
        var r = IndemnizacaoCalculator.AvaliarFase(Fase2, Capital, Sementeira, [], depois, "X");

        Assert.Equal(EstadoAvaliacaoFase.SuspensaDadosInsuficientes, r.Estado);
        Assert.Null(r.ValorCalculado);
        Assert.Null(r.Severidade);
        Assert.Contains("não é zero", r.MensagemSimples);
    }

    [Fact]
    public void UltimoDiaComLeituraEMenosDe80Porcento_Suspensa()
    {
        // 20 de 30 dias (67%), incluindo o último dia da janela
        var leituras = SerieB112.Where((_, i) => i < 19 || i == 29).ToList();
        var r = IndemnizacaoCalculator.AvaliarFase(Fase2, Capital, Sementeira, leituras, Hoje, "X");

        Assert.Equal(EstadoAvaliacaoFase.SuspensaDadosInsuficientes, r.Estado);
        Assert.Null(r.ValorCalculado);
        Assert.StartsWith("Fase 2: só 20 de 30 dias com dados (< 80%)", r.PassoResumo);
    }

    [Fact]
    public void UltimoDiaComLeituraE80PorcentoOuMais_Fechada_DiasEmFaltaContamZero()
    {
        // 24 de 30 dias (80%), incluindo o último
        var leituras = Serie(Fase2, RoteirosChuva.Fase2CenarioA).Where((_, i) => i < 23 || i == 29).ToList();
        var esperado = leituras.Sum(l => l.Item2);
        var r = IndemnizacaoCalculator.AvaliarFase(Fase2, Capital, Sementeira, leituras, Hoje, "X");

        Assert.Equal(EstadoAvaliacaoFase.Fechada, r.Estado);
        Assert.Equal(24, r.DiasComDados);
        Assert.Equal(esperado, r.AcumuladoMm);
        Assert.NotNull(r.ValorCalculado);
        Assert.Contains("os dias sem leitura contam 0 mm", r.Passos[0]);
    }

    [Fact]
    public void JanelaIncompletaSemUltimoDia_EmObservacao()
    {
        var r = IndemnizacaoCalculator.AvaliarFase(Fase2, Capital, Sementeira, Serie(Fase2, RoteirosChuva.Fase2CenarioA).Take(10).ToList(), Hoje, "X");

        Assert.Equal(EstadoAvaliacaoFase.EmObservacao, r.Estado);
        Assert.Null(r.ValorCalculado);
        Assert.EndsWith("(provisório)", r.PassoResumo);
    }

    [Fact]
    public void Total_LimitadoAoCapital()
    {
        var pesada = new FaseCobertura { Nome = "Fase X", DiaInicio = 0, DiaFim = 29, PesoCapital = 0.80m, GatilhoMm = 60m, SaidaMm = 20m };
        var outra = new FaseCobertura { Nome = "Fase Y", DiaInicio = 30, DiaFim = 59, PesoCapital = 0.60m, GatilhoMm = 90m, SaidaMm = 30m };
        var leituras = Total(pesada, 0m).Concat(Total(outra, 0m)).ToList();

        var r = IndemnizacaoCalculator.Calcular([pesada, outra], Capital, Sementeira, leituras, Hoje, "X");

        Assert.Equal(700_000m, r.Fases.Sum(f => f.ValorCalculado));
        Assert.Equal(Capital, r.Total);
        Assert.Contains("limitado ao capital de 500 000 AOA", r.Passos[^1]);
    }

    [Fact]
    public void LeiturasForaDaJanela_SaoIgnoradas()
    {
        var todas = Serie(Fase1, RoteirosChuva.Fase1).Concat(Serie(Fase2, RoteirosChuva.Fase2CenarioA)).ToList();
        var r = IndemnizacaoCalculator.AvaliarFase(Fase2, Capital, Sementeira, todas, Hoje, "X");
        Assert.Equal(44m, r.AcumuladoMm);
    }

    [Fact]
    public void DecimaisEmMmELitros_MesmoFormato()
    {
        var r = IndemnizacaoCalculator.AvaliarFase(Fase2, Capital, Sementeira, Total(Fase2, 12.5m).Take(1).ToList(), Hoje, "X");
        Assert.Contains("12,5 mm (12,5 litros por metro quadrado)", r.Explicacao);
    }
}
