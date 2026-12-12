using CadeLabs.Application.Models;
using CadeLabs.Application.Validation;

namespace CadeLabs.Tests;

public class ParametrosProdutoValidatorTests
{
    private static ParametrosProduto Validos(
        decimal taxa = 0.042m, decimal margem = 0.28m, decimal imposto = 0.03m, decimal capitalHa = 250_000m, int prazo = 15,
        decimal minimo = 0.8m, decimal limite = 1_000_000m, IReadOnlyList<ParametrosFase>? fases = null) =>
        new(taxa, margem, imposto, capitalHa, prazo, minimo, limite, fases ??
        [
            new ParametrosFase("Fase 1 · Estabelecimento", 0, 29, 0.40m, 60m, 20m),
            new ParametrosFase("Fase 2 · Floração", 30, 59, 0.60m, 90m, 30m)
        ]);

    [Fact]
    public void ParametrosDoSeed_SaoValidos() => Assert.Empty(ParametrosProdutoValidator.Validar(Validos()));

    [Theory]
    [InlineData(0.51, "taxa")]
    [InlineData(-0.01, "taxa")]
    public void Taxa_ForaDe0a05(decimal taxa, string palavra) =>
        Assert.Contains(ParametrosProdutoValidator.Validar(Validos(taxa: taxa)), e => e.Contains(palavra));

    [Fact]
    public void Margem_Imposto_Capital_Prazo_Minimo_Limite_ForaDosLimites()
    {
        Assert.Contains(ParametrosProdutoValidator.Validar(Validos(margem: 1.1m)), e => e.Contains("margem"));
        Assert.Contains(ParametrosProdutoValidator.Validar(Validos(imposto: 0.6m)), e => e.Contains("imposto"));
        Assert.Contains(ParametrosProdutoValidator.Validar(Validos(capitalHa: 0)), e => e.Contains("capital por hectare"));
        Assert.Contains(ParametrosProdutoValidator.Validar(Validos(prazo: 61)), e => e.Contains("prazo de adesão"));
        Assert.Contains(ParametrosProdutoValidator.Validar(Validos(minimo: 0.4m)), e => e.Contains("mínimo de dias"));
        Assert.Contains(ParametrosProdutoValidator.Validar(Validos(limite: -1)), e => e.Contains("limite"));
    }

    [Fact]
    public void LimiteZero_EValido() => Assert.Empty(ParametrosProdutoValidator.Validar(Validos(limite: 0)));

    [Fact]
    public void SemFases_Erro() =>
        Assert.Contains(ParametrosProdutoValidator.Validar(Validos(fases: [])), e => e.Contains("pelo menos uma fase"));

    [Fact]
    public void PrimeiraFase_TemDeComecarNoDia0() =>
        Assert.Contains(ParametrosProdutoValidator.Validar(Validos(fases:
        [
            new ParametrosFase("A", 1, 29, 0.4m, 60m, 20m), new ParametrosFase("B", 30, 59, 0.6m, 90m, 30m)
        ])), e => e.Contains("dia 0"));

    [Fact]
    public void Fases_Sobrepostas_E_ComBuraco()
    {
        Assert.Contains(ParametrosProdutoValidator.Validar(Validos(fases:
            [new ParametrosFase("A", 0, 30, 0.4m, 60m, 20m), new ParametrosFase("B", 30, 59, 0.6m, 90m, 30m)])), e => e.Contains("sobrepõe"));
        Assert.Contains(ParametrosProdutoValidator.Validar(Validos(fases:
            [new ParametrosFase("A", 0, 28, 0.4m, 60m, 20m), new ParametrosFase("B", 30, 59, 0.6m, 90m, 30m)])), e => e.Contains("intervalo"));
    }

    [Fact]
    public void SomaDosPesos_TemDeSer1_ComTolerancia()
    {
        Assert.Contains(ParametrosProdutoValidator.Validar(Validos(fases:
            [new ParametrosFase("A", 0, 29, 0.4m, 60m, 20m), new ParametrosFase("B", 30, 59, 0.5m, 90m, 30m)])), e => e.Contains("soma dos pesos"));
        Assert.Empty(ParametrosProdutoValidator.Validar(Validos(fases:
            [new ParametrosFase("A", 0, 29, 0.33335m, 60m, 20m), new ParametrosFase("B", 30, 59, 0.66665m, 90m, 30m)])));
    }

    [Theory]
    [InlineData(30, 30)]  // gatilho = saída
    [InlineData(20, 30)]  // gatilho < saída
    public void Gatilho_TemDeSerMaiorQueSaida(decimal gatilho, decimal saida) =>
        Assert.Contains(ParametrosProdutoValidator.Validar(Validos(fases:
            [new ParametrosFase("A", 0, 29, 0.4m, 60m, 20m), new ParametrosFase("B", 30, 59, 0.6m, gatilho, saida)])), e => e.Contains("gatilho"));

    [Fact]
    public void SaidaNegativa_Erro() =>
        Assert.Contains(ParametrosProdutoValidator.Validar(Validos(fases:
            [new ParametrosFase("A", 0, 29, 0.4m, 60m, -1m), new ParametrosFase("B", 30, 59, 0.6m, 90m, 30m)])), e => e.Contains("saída não pode ser negativa"));
}
