using CadeLabs.Application.Calculators;
using CadeLabs.Application.Parametros;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Tests;

/// <summary>T5 da noite (P3b): explicação em cadeia e propriedades do cálculo.</summary>
public class NoiteExplicacaoTests
{
    private static EntradasSinistro Base(decimal chuva = 90m, decimal capital = 200_000m, decimal comprometido = 0m) =>
        new(capital, comprometido, 0m, chuva, 180m, Fixtures.Tabela.Niveis, null, null, 10m, 5m, 1_000_000m, new(true, true, null, true, true));

    [Fact]
    public void MesmoResultado_Em1000Recalculos()
    {
        var primeiro = SinistroCalculator.Avaliar(Base());
        for (var i = 0; i < 1000; i++)
        {
            var r = SinistroCalculator.Avaliar(Base());
            Assert.Equal(primeiro.Valor, r.Valor);
            Assert.Equal(primeiro.Estado, r.Estado);
        }
    }

    [Fact]
    public void NaSeca_MenosChuvaNuncaPagaMenos()
    {
        var anterior = decimal.MaxValue;
        for (var chuva = 0m; chuva <= 250m; chuva += 0.5m)
        {
            var v = SinistroCalculator.Avaliar(Base(chuva)).Valor;
            Assert.True(v <= anterior, $"com {chuva} mm pagou {v}, mais do que com menos chuva ({anterior})");
            anterior = v;
        }
    }

    [Fact]
    public void Indemnizacao_NuncaPassaOCapital()
    {
        var rnd = new Random(20261216);
        for (var i = 0; i < 2000; i++)
        {
            var capital = rnd.Next(50_000, 10_000_000);
            var comprometido = rnd.Next(0, capital * 2);
            var r = SinistroCalculator.Avaliar(Base(rnd.Next(0, 300), capital, comprometido));
            Assert.True(r.Valor <= capital);
            Assert.True(r.Valor <= Math.Max(0, capital - comprometido));
        }
    }

    [Fact]
    public void Evento_TemAOrdem_Medido_Regra_Parametros_Resultado_Sensibilidade_Margem_Risco()
    {
        var e = new EventoSinistro { Fonte = "CHIRPS", FonteVersao = "v3.0", ChuvaMm = 90m, NormalMm = 180m, JanelaFim = new(2027, 1, 25), Estado = EstadoEventoSinistro.Aprovado };
        var x = ExplicacaoCadeia.Evento(e, Base(), new SnapshotRegras(null, 1, DateTime.UtcNow,
            [new ParametroFotografado("SECA_2_INDEMNIZACAO_PCT", 1, EstadoParametro.Ilustrativo, 50m, "% do capital")]));
        Assert.Equal(100_000m, x.Resultado.Valor);
        Assert.Equal(2, x.Sensibilidade.Count);
        Assert.False(x.MargemErro.Limitrofe);
        var linhas = x.Texto.Split('\n');
        Assert.Equal(7, linhas.Length);
        for (var i = 0; i < 7; i++) Assert.StartsWith($"{i + 1}.", linhas[i]);
        Assert.Contains("CHIRPS", linhas[0]);
        Assert.Contains("SECA_2_INDEMNIZACAO_PCT v1", linhas[2]);
    }
}
