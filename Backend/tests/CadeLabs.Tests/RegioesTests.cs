using CadeLabs.Domain.Catalogos;

namespace CadeLabs.Tests;

/// <summary>Regiões climáticas (P5 §D): época chuvosa e a época mais próxima para a mensagem de recusa.</summary>
public class RegioesTests
{
    private static RegiaoChuva R7 => CatalogoRegioes.Todas.Single(r => r.Codigo == "R7"); // 20/09 a 12/05

    [Fact]
    public void ForaDaEpoca_DepoisDoFim_MostraAProximaEpoca()
    {
        // 20/06/2027: a época 2026/27 já acabou (12/05); a mensagem indica quando volta a poder semear.
        var (inicio, fim) = R7.EpocaMaisProxima(new DateOnly(2027, 6, 20));
        Assert.Equal(new DateOnly(2027, 9, 20), inicio);
        Assert.Equal(new DateOnly(2028, 5, 12), fim);
    }

    [Fact]
    public void ForaDaEpoca_PertoDoInicio_MostraAEpocaQueVemAi()
    {
        var (inicio, _) = R7.EpocaMaisProxima(new DateOnly(2027, 8, 30));
        Assert.Equal(new DateOnly(2027, 9, 20), inicio);
    }

    [Fact]
    public void DentroDaEpoca_DevolveAEpocaQueContemAData()
    {
        var (inicio, fim) = R7.EpocaMaisProxima(new DateOnly(2027, 1, 15));
        Assert.Equal(new DateOnly(2026, 9, 20), inicio);
        Assert.Equal(new DateOnly(2027, 5, 12), fim);
        Assert.True(R7.DentroDaEpoca(new DateOnly(2027, 1, 15), 15));
        Assert.True(R7.DentroDaEpoca(new DateOnly(2027, 5, 27), 15));
        Assert.False(R7.DentroDaEpoca(new DateOnly(2027, 5, 28), 15));
    }

    [Fact]
    public void Provincias21_TodasTemRegiao()
    {
        Assert.Equal(21, CatalogoProvincias.Todas.Count);
        Assert.All(CatalogoProvincias.Todas, p => Assert.NotNull(CatalogoRegioes.Obter(p.RegiaoCodigo)));
    }
}
