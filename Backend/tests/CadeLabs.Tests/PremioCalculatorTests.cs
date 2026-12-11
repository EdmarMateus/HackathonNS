using CadeLabs.Application.Calculators;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Tests;

public class PremioCalculatorTests
{
    private static ProdutoSeguro Milho() => new()
    {
        Nome = "Seguro Milho Sequeiro",
        Cultura = Cultura.Milho,
        TaxaPremio = 0.042m,
        MargemPercentual = 0.28m,
        ImpostoPercentual = 0.03m,
        CapitalPorHectare = 250_000m,
        PrazoAdesaoDiasAposSementeira = 15
    };

    [Fact]
    public void CasoDeOuro_Capital500000()
    {
        var r = PremioCalculator.Calcular(500_000m, Milho());

        Assert.Equal(21_000m, r.Puro);
        Assert.Equal(5_880m, r.Margem);
        Assert.Equal(806.40m, r.Imposto);
        Assert.Equal(27_686.40m, r.Total);
    }

    [Fact]
    public void Passos_ExplicamCadaContaEmTexto()
    {
        var r = PremioCalculator.Calcular(500_000m, Milho());

        Assert.Equal(
        [
            "Prémio puro: capital 500 000 × 4,2% = 21 000 AOA",
            "Margem: 21 000 × 28% = 5 880 AOA",
            "Imposto: (21 000 + 5 880) × 3% = 806,40 AOA",
            "Total a pagar: 21 000 + 5 880 + 806,40 = 27 686,40 AOA"
        ], r.Passos);
    }

    [Fact]
    public void ArredondaCadaParcelaADuasCasas()
    {
        // 123 456,78 × 4,2% = 5 185,18476 → 5 185,18
        var r = PremioCalculator.Calcular(123_456.78m, 0.042m, 0.28m, 0.03m);

        Assert.Equal(5_185.18m, r.Puro);
        Assert.Equal(1_451.85m, r.Margem);   // 1 451,8504
        Assert.Equal(199.11m, r.Imposto);    // (5 185,18 + 1 451,85) × 3% = 199,1109
        Assert.Equal(r.Puro + r.Margem + r.Imposto, r.Total);
    }

    [Fact]
    public void CapitalZero_PremioZero()
    {
        var r = PremioCalculator.Calcular(0m, Milho());
        Assert.Equal(0m, r.Total);
    }
}
