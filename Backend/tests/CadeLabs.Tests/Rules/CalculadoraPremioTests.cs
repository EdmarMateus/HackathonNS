using CadeLabs.Domain.Rules;

namespace CadeLabs.Tests.Rules;

public sealed class CalculadoraPremioTests
{
    [Theory]
    [InlineData(100000, 2.5, 2500)]
    [InlineData(100000, 0, 0)]
    [InlineData(100.01, 1, 1)]
    public void CalculaPremioComTaxaExplicita(decimal capital, decimal taxa, decimal esperado) =>
        Assert.Equal(esperado, CalculadoraPremio.Calcular(capital, taxa, 2, MidpointRounding.AwayFromZero).PremioAoa);

    [Theory]
    [InlineData(0, 1)]
    [InlineData(100, -1)]
    public void RejeitaCapitalOuTaxaInvalidos(decimal capital, decimal taxa) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => CalculadoraPremio.Calcular(capital, taxa, 2, MidpointRounding.AwayFromZero));
}
