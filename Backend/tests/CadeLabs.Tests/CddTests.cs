using CadeLabs.Application.Calculators;
using CadeLabs.Application.Calculators.Indicadores;
using CadeLabs.Application.Models;
using CadeLabs.Application.Validation;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Tests;

/// <summary>
/// CDD = maior sequência de dias seguidos com menos de 1 mm. Regra escolhida para dias em falta: um dia sem leitura
/// QUEBRA a sequência (não se assume seco). Se faltarem dias de mais, é o mínimo de dados do produto que suspende a fase.
/// </summary>
public class CddTests
{
    private static readonly DateOnly Ini = new(2026, 11, 1);
    private static readonly DateOnly Fim = Ini.AddDays(9); // 10 dias

    private static List<(DateOnly, decimal)> Serie(params decimal?[] mm) =>
        mm.Select((v, i) => (Ini.AddDays(i), v)).Where(x => x.v is not null).Select(x => (x.Item1, x.v!.Value)).ToList();

    private static decimal Cdd(List<(DateOnly, decimal)> l) => CatalogoIndicadores.Cdd.Calcular(l, Ini, Fim).Valor;

    [Fact]
    public void SequenciaNoInicio() => Assert.Equal(4m, Cdd(Serie(0, 0, 0.5m, 0, 5, 3, 0, 2, 8, 1)));

    [Fact]
    public void SequenciaNoFim() => Assert.Equal(5m, Cdd(Serie(3, 0, 4, 2, 6, 0, 0, 0.9m, 0, 0)));

    [Fact]
    public void UmMilimetro_NaoEDiaSeco() => Assert.Equal(2m, Cdd(Serie(0, 0, 1, 0, 0, 1, 5, 5, 5, 5)));

    [Fact]
    public void TodosChuvosos_Zero() => Assert.Equal(0m, Cdd(Serie(2, 2, 2, 2, 2, 2, 2, 2, 2, 2)));

    [Fact]
    public void DiaEmFalta_QuebraASequencia()
    {
        // 0 0 0 [falta] 0 0 0 0 5 5 → 4 (não 8)
        Assert.Equal(4m, Cdd(Serie(0, 0, 0, null, 0, 0, 0, 0, 5, 5)));
    }

    [Fact]
    public void ForaDaJanela_NaoConta() =>
        Assert.Equal(1m, CatalogoIndicadores.Cdd.Calcular(
            [(Ini.AddDays(-3), 0m), (Ini.AddDays(-2), 0m), (Ini.AddDays(-1), 0m), (Ini, 0m), (Ini.AddDays(1), 4m)], Ini, Fim).Valor);

    [Theory]
    [InlineData(5, 0)]      // ≤ gatilho
    [InlineData(10, 0)]
    [InlineData(15, 0.5)]   // (15−10)/(20−10)
    [InlineData(20, 1)]
    [InlineData(25, 1)]
    public void Severidade_SobeComOsDiasSecos(decimal dias, decimal esperada) =>
        Assert.Equal(esperada, CatalogoIndicadores.Cdd.Severidade(dias, 10m, 20m));

    private static readonly FaseCobertura FaseCdd = new()
    {
        Nome = "Floração (dias secos)", DiaInicio = 0, DiaFim = 29, PesoCapital = 1m, GatilhoMm = 10m, SaidaMm = 20m, Indice = TipoIndice.Cdd
    };

    [Fact]
    public void FaseCdd_FechaECalculaValor_ComExplicacaoDoIndice()
    {
        // 15 dias secos seguidos no meio de 30 dias com dados → severidade 50% → 250 000 de 500 000
        var leituras = Enumerable.Range(0, 30).Select(i => (Ini.AddDays(i), i is >= 5 and < 20 ? 0m : 6m)).ToList();
        var r = IndemnizacaoCalculator.AvaliarFase(FaseCdd, 500_000m, Ini, leituras, Ini.AddDays(40), "INAMET Lubango");

        Assert.Equal(EstadoAvaliacaoFase.Fechada, r.Estado);
        Assert.Equal(TipoIndice.Cdd, r.Indice);
        Assert.Equal(15m, r.ValorIndice);
        Assert.Equal("dias", r.UnidadeIndice);
        Assert.Equal(250_000m, r.ValorCalculado);
        Assert.Contains(r.Passos, p => p.StartsWith("Índice usado: dias secos seguidos (CDD) (dias), porque"));
    }

    [Fact]
    public void FaseCddGravada_Explicacao_FalaEmDiasSecos_NaoEmMm()
    {
        // A avaliação gravada só guarda mm; a reconstrução tem de voltar a falar do índice da fase.
        var leituras = Enumerable.Range(0, 30).Select(i => (Ini.AddDays(i), i is >= 5 and < 20 ? 0m : 6m)).ToList();
        var calculada = IndemnizacaoCalculator.AvaliarFase(FaseCdd, 500_000m, Ini, leituras, Ini.AddDays(40), "INAMET Lubango");
        var gravada = new AvaliacaoFase
        {
            FaseId = FaseCdd.Id, AcumuladoMm = calculada.AcumuladoMm, DiasComDados = calculada.DiasComDados, DiasJanela = calculada.DiasJanela,
            Estado = calculada.Estado, Severidade = calculada.Severidade ?? 0m, ValorCalculado = calculada.ValorCalculado ?? 0m, Explicacao = calculada.Explicacao,
        };

        var r = CadeLabs.Application.Mappers.AvaliacaoFaseMapper.ToResultado(FaseCdd, gravada, Ini, 500_000m, IndemnizacaoCalculator.CoberturaMinima, leituras, Ini.AddDays(40), "INAMET Lubango");

        Assert.Equal(calculada.MensagemSimples, r.MensagemSimples);
        Assert.Contains("dias", r.MensagemSimples);
        Assert.DoesNotContain("mm de chuva", r.MensagemSimples);
        Assert.Equal(TipoIndice.Cdd, r.Indice);
        Assert.Equal(15m, r.ValorIndice);
        Assert.Equal(250_000m, r.ValorCalculado); // o valor é o gravado
    }

    [Fact]
    public void FaseCdd_PoucosDados_Suspende_NuncaZero()
    {
        // só 10 de 30 dias com dados, fase terminada há mais de 10 dias → suspensa (mínimo 80%)
        var leituras = Enumerable.Range(0, 10).Select(i => (Ini.AddDays(i), 0m)).ToList();
        var r = IndemnizacaoCalculator.AvaliarFase(FaseCdd, 500_000m, Ini, leituras, Ini.AddDays(45), "INAMET Lubango");

        Assert.Equal(EstadoAvaliacaoFase.SuspensaDadosInsuficientes, r.Estado);
        Assert.Null(r.ValorCalculado);
        Assert.Null(r.Severidade);
    }

    [Fact]
    public void AcumuladaMm_ContinuaIgual_EDizOIndice()
    {
        var fase = Fixtures.Milho().Fases[1]; // gatilho 90, saída 30
        var leituras = Enumerable.Range(30, 30).Select(i => (Ini.AddDays(i), i < 52 ? 2m : 0m)).ToList(); // 44 mm
        var r = IndemnizacaoCalculator.AvaliarFase(fase, 500_000m, Ini, leituras, Ini.AddDays(70), "INAMET Lubango");

        Assert.Equal(230_000m, r.ValorCalculado);
        Assert.Equal(44m, r.ValorIndice);
        Assert.Contains(r.Passos, p => p.StartsWith("Índice usado: chuva acumulada (mm)"));
    }

    [Fact]
    public void Spi_AindaNaoDisponivel_NaoInventaValores()
    {
        var r = CatalogoIndicadores.Spi.Calcular([(Ini, 10m)], Ini, Fim);
        Assert.False(r.Disponivel);
        Assert.Equal("Indicador ainda não disponível: falta a série histórica da estação.", r.Motivo);

        var erros = ParametrosProdutoValidator.Validar(new ParametrosProduto(0.04m, 0.2m, 0.03m, 100_000m, 15, 0.8m, 0m,
            [new ParametrosFase("Única", 0, 29, 1m, 1m, 0m, TipoIndice.Spi)]));
        Assert.Contains(erros, e => e.Contains("ainda não disponível"));
    }

    [Fact]
    public void Validador_Cdd_SaidaMaiorQueGatilho_ECabeNaFase()
    {
        ParametrosProduto P(decimal g, decimal s) => new(0.04m, 0.2m, 0.03m, 100_000m, 15, 0.8m, 0m,
            [new ParametrosFase("Única", 0, 29, 1m, g, s, TipoIndice.Cdd)]);
        Assert.Empty(ParametrosProdutoValidator.Validar(P(10, 20)));
        Assert.Contains(ParametrosProdutoValidator.Validar(P(20, 10)), e => e.Contains("tem de ser maior que o gatilho"));
        Assert.Contains(ParametrosProdutoValidator.Validar(P(10, 40)), e => e.Contains("não cabe na fase"));
    }
}
