using CadeLabs.Domain.Rules;

namespace CadeLabs.Tests.Rules;

public sealed class MotorDeActivacaoTests
{
    [Theory]
    [InlineData(0.80, NivelSeveridade.VinteECinco)]
    [InlineData(0.60, NivelSeveridade.Cinquenta)]
    [InlineData(0.40, NivelSeveridade.Cem)]
    public void SecaActivaNoLimiteInclusivo(double racio, NivelSeveridade esperado)
    {
        var resultado = MotorDeActivacao.Avaliar(TipoRisco.Seca, (decimal)racio * 100m, 100m);
        Assert.Equal(esperado, resultado.Nivel);
    }

    [Theory]
    [InlineData(1.30, NivelSeveridade.VinteECinco)]
    [InlineData(1.50, NivelSeveridade.Cinquenta)]
    [InlineData(1.80, NivelSeveridade.Cem)]
    public void ExcessoActivaNoLimiteInclusivo(double racio, NivelSeveridade esperado)
    {
        var resultado = MotorDeActivacao.Avaliar(TipoRisco.ExcessoChuva, (decimal)racio * 100m, 100m);
        Assert.Equal(esperado, resultado.Nivel);
    }

    [Fact]
    public void RacioSemLimiteNaoActiva() =>
        Assert.Equal(NivelSeveridade.SemActivacao, MotorDeActivacao.Avaliar(TipoRisco.Seca, 90m, 100m).Nivel);

    [Theory]
    [InlineData(-1, 100)]
    [InlineData(1, 0)]
    public void RejeitaValoresDeReferenciaInvalidos(decimal precip, decimal referencia) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => MotorDeActivacao.Avaliar(TipoRisco.Seca, precip, referencia));
}
