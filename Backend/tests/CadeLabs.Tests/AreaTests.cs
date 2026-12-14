using CadeLabs.Application.Mappers;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.ValueObjects;

namespace CadeLabs.Tests;

public class AreaTests
{
    [Theory]
    [InlineData(2, UnidadeArea.Ha, 2)]
    [InlineData(20_000, UnidadeArea.M2, 2)]
    [InlineData(0.02, UnidadeArea.Km2, 2)]
    [InlineData(2.5, UnidadeArea.Km2, 250)]
    [InlineData(1, UnidadeArea.M2, 0.0001)]
    [InlineData(12_345, UnidadeArea.M2, 1.2345)]
    public void Converte_ParaHectares(decimal valor, UnidadeArea unidade, decimal hectares)
    {
        var a = Area.De(valor, unidade);
        Assert.Equal(hectares, a.Hectares);
        Assert.Equal(valor, a.Valor);
        Assert.Equal(unidade, a.Unidade);
    }

    [Fact]
    public void Arredonda_A4Casas_AwayFromZero()
    {
        Assert.Equal(0.0002m, Area.De(1.5m, UnidadeArea.M2).Hectares);   // 0,00015 → 0,0002
        Assert.Equal(1.2346m, Area.De(12_345.5m, UnidadeArea.M2).Hectares);
    }

    [Theory]
    [InlineData(0, UnidadeArea.Ha)]
    [InlineData(-1, UnidadeArea.Km2)]
    [InlineData(0.4, UnidadeArea.M2)] // menos de 1 m² arredonda a 0 ha
    public void Recusa_AreaZeroNegativaOuDemasiadoPequena(decimal valor, UnidadeArea unidade) =>
        Assert.Throws<DomainException>(() => Area.De(valor, unidade));

    [Fact]
    public void Recusa_ValoresAbsurdos_LimiteConfiguravel()
    {
        Assert.Throws<DomainException>(() => Area.De(1_001m, UnidadeArea.Km2));          // 100 100 ha > 100 000
        Assert.Equal(1_000m, Area.De(10m, UnidadeArea.Km2, maximoHectares: 1_000m).Hectares);
        Assert.Throws<DomainException>(() => Area.De(11m, UnidadeArea.Km2, maximoHectares: 1_000m));
    }

    [Theory]
    [InlineData("ha", UnidadeArea.Ha)]
    [InlineData(null, UnidadeArea.Ha)]
    [InlineData("M2", UnidadeArea.M2)]
    [InlineData("m²", UnidadeArea.M2)]
    [InlineData("km2", UnidadeArea.Km2)]
    [InlineData("km²", UnidadeArea.Km2)]
    public void LeUnidades(string? texto, UnidadeArea esperada) => Assert.Equal(esperada, Area.LerUnidade(texto));

    [Fact]
    public void UnidadeDesconhecida_Recusa() => Assert.Throws<DomainException>(() => Area.LerUnidade("acre"));

    [Fact]
    public void TextoDeConversao()
    {
        Assert.Equal("2,5 km² = 250 ha", AreaMapper.Original(250m, UnidadeArea.Km2, 2.5m).Texto);
        Assert.Equal("2 ha", AreaMapper.Original(2m, UnidadeArea.Ha, null).Texto);
        // Registos antigos (sem valor original) mostram a conversão a partir dos hectares.
        Assert.Equal(20_000m, AreaMapper.Original(2m, UnidadeArea.M2, null).Valor);
    }
}
