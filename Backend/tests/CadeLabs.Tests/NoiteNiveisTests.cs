using CadeLabs.Application.Calculators;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Tests;

/// <summary>T2 da noite: janela, níveis, climatologia e versão publicada imutável.</summary>
public class NoiteNiveisTests
{
    public static readonly IReadOnlyList<NivelSeveridade> Aceitacao =
        [new(1, 70m, 25m, 8m), new(2, 55m, 50m, 5m), new(3, 40m, 100m, 2m)];

    [Fact]
    public void Aceitacao_Capital200000_Carregamento40_DaPremio18200()
    {
        var r = PremioNiveisCalculator.Calcular(200_000m, Aceitacao, 40m);
        Assert.Equal(13_000.00m, r.PerdaEsperada);
        Assert.Equal(18_200.00m, r.Premio);
        Assert.Equal(4, r.Passos.Count);
    }

    [Theory]
    [InlineData(130, null)]   // 72 % da normal de 180
    [InlineData(126, 1)]      // 70 %
    [InlineData(99, 2)]       // 55 %
    [InlineData(72, 3)]       // 40 %
    [InlineData(0, 3)]
    public void Atingido_PeloLimiteDaNormal(int chuva, int? nivel) =>
        Assert.Equal(nivel, NivelSeveridade.Atingido(Aceitacao, chuva, 180m)?.Nivel);

    [Fact]
    public void Niveis_Sobrepostos_OuForaDeOrdem_SaoRecusados()
    {
        var e = Assert.Throws<ValidacaoException>(() => NivelSeveridade.Validar([new(1, 70m, 25m, 8m), new(2, 75m, 50m, 5m)]));
        Assert.Equal(NivelSeveridade.Invalidos, e.Codigo);
        Assert.Throws<ValidacaoException>(() => NivelSeveridade.Validar([new(1, 70m, 50m, 8m), new(2, 55m, 25m, 5m)]));
        Assert.Throws<ValidacaoException>(() => NivelSeveridade.Validar([new(1, 70m, 25m, 8m), new(3, 40m, 100m, 2m)]));
        Assert.Equal(3, NivelSeveridade.Validar(Aceitacao.Reverse()).Count);
    }

    [Theory]
    [InlineData(30, true)]
    [InlineData(5, true)]
    [InlineData(31, false)]
    [InlineData(0, false)]
    public void Janela_MultiplaDe5Dias(int dias, bool valida)
    {
        if (valida) Assert.Equal(dias / 5, JanelaObservacao.Criar(10, dias).Pentadas);
        else Assert.Throws<ValidacaoException>(() => JanelaObservacao.Criar(10, dias));
    }

    [Fact]
    public void Climatologia_Valida_ERecusaNormalZero()
    {
        Assert.Equal(180m, ClimatologiaJanela.Criar(180m, 1991, 2020, 50m, "CHIRPS", "mediana").NormalMm);
        Assert.Throws<ValidacaoException>(() => ClimatologiaJanela.Criar(0m, 1991, 2020, 50m, "CHIRPS", "mediana"));
    }

    [Fact]
    public void VersaoPublicada_SoMudaActivoERaiz()
    {
        Assert.Empty(RegrasVersaoProduto.Proibidas(["Activo", "ProdutoRaizId", "UpdatedAt"]));
        Assert.Equal(["TaxaPremio"], RegrasVersaoProduto.Proibidas(["Activo", "TaxaPremio"]));
    }
}
