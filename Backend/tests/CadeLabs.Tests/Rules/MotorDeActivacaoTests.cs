using CadeLabs.Domain.Rules;
using Xunit;

namespace CadeLabs.Tests.Rules;

public class MotorDeActivacaoTests
{
    private static readonly RegrasCobertura Seca = new(SentidoLimiar.AteLimite,
        [new("25%", 80, 0.25m), new("50%", 60, 0.50m), new("75%", 40, 0.75m), new("100%", 20, 1.00m)], "teste-v1");

    private static readonly RegrasCobertura Excesso = new(SentidoLimiar.DesdeLimite,
        [new("25%", 180, 0.25m), new("50%", 220, 0.50m), new("75%", 260, 0.75m), new("100%", 300, 1.00m)], "teste-v1");

    private static ResultadoJanela Janela(int mm) => new(true, mm, 30, 30, []);

    [Theory]
    [InlineData(81, 0)] [InlineData(80, 25000)] [InlineData(60, 50000)] [InlineData(20, 100000)]
    public void Seca_segue_a_tabela_do_PM(int mm, int esperado) =>
        Assert.Equal((decimal)esperado, MotorDeActivacao.Avaliar(Seca, 100_000m, Janela(mm)).Indemnizacao);

    [Theory]
    [InlineData(179, 0)] [InlineData(180, 25000)] [InlineData(220, 50000)] [InlineData(300, 100000)]
    public void Excesso_segue_a_tabela_do_PM(int mm, int esperado) =>
        Assert.Equal((decimal)esperado, MotorDeActivacao.Avaliar(Excesso, 100_000m, Janela(mm)).Indemnizacao);

    [Fact]
    public void Dez_dias_de_2mm_dao_20mm()
    {
        var ini = new DateOnly(2027, 1, 1);
        var dias = Enumerable.Range(0, 10).Select(i => new DiaObservado(ini.AddDays(i), 2m));
        var r = CalculadoraAcumulado.Calcular(ini, ini.AddDays(9), dias);
        Assert.True(r.Valida);
        Assert.Equal(20m, r.AcumuladoMm);
    }

    [Fact]
    public void Dia_em_falta_bloqueia_a_decisao()
    {
        var ini = new DateOnly(2027, 1, 1);
        var dias = Enumerable.Range(0, 10).Where(i => i != 5).Select(i => new DiaObservado(ini.AddDays(i), 2m));
        var janela = CalculadoraAcumulado.Calcular(ini, ini.AddDays(9), dias);
        Assert.False(janela.Valida);
        Assert.Equal(EstadoAvaliacao.Bloqueado, MotorDeActivacao.Avaliar(Seca, 100_000m, janela).Estado);
    }

    [Fact]
    public void Fontes_que_invertem_a_decisao_vao_para_analise() =>
        Assert.Equal(EstadoAvaliacao.RequerAnalise,
            MotorDeActivacao.Avaliar(Seca, 100_000m, Janela(70), confirmacaoMm: 95m).Estado);
}