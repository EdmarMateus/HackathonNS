using CadeLabs.Domain.Rules;

namespace CadeLabs.Tests.Rules;

public sealed class CalculadoraPremioTests
{
    private static readonly RegrasCobertura Regras = new(SentidoLimiar.AteLimite,
        [new NivelPagamento("25%", 100m, 0.25m)], "teste-v1");

    [Fact]
    public void CalculaPremioComBaseNaMediaHistoricaEComponentesDeclarados()
    {
        var historico = new decimal[] { 100m, 200m };
        var componentes = new ComponentesPremio(0.10m, 0.05m, 0m, 0m, 0.10m);

        var resultado = CalculadoraPremio.Calcular(Regras, historico, 100_000m, componentes);

        Assert.Equal(0.125m, resultado.TaxaPura);
        Assert.Equal(12_500m, resultado.PremioPuro);
        Assert.Equal(15_812.50m, resultado.PremioComercial);
        Assert.Equal(2, resultado.CampanhasUtilizadas);
        Assert.Equal(0.5m, resultado.FrequenciaActivacao);
        Assert.Equal(25_000m, resultado.PerdaMaximaAoa);
    }

    [Fact]
    public void RejeitaHistoricoVazio()
    {
        var componentes = new ComponentesPremio(0m, 0m, 0m, 0m, 0m);

        Assert.Throws<ArgumentException>(() =>
            CalculadoraPremio.Calcular(Regras, [], 100_000m, componentes));
    }
}
