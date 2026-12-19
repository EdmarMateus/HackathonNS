using CadeLabs.Application.Calculators;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Services;
using CadeLabs.Application.Subscricao;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Tests;

/// <summary>Anexo A.5 e A.7: qualidade da série, preenchimento, quando se determina o evento, contingência, risco de base e conta.</summary>
public class AnexoASerieTests
{
    private static readonly DateOnly Ini = Fixtures.PeriodoInicio, Fim = Fixtures.PeriodoFim; // 151 dias
    private static readonly RegrasIndice Regras = NoiteSinistroTests.Regras;
    private const decimal Normal = 604m; // 4 mm por dia

    /// <summary>Série de 4 mm × índice por dia; <paramref name="falta"/> diz que dias não têm a fonte principal.</summary>
    private static IReadOnlyList<DiaIndice> Serie(decimal indice, Func<int, bool>? falta = null, bool satelite = true, DateOnly? ate = null)
    {
        var mm = 4m * indice / 100m;
        var principal = Enumerable.Range(0, 151).Where(i => falta?.Invoke(i) != true && Ini.AddDays(i) <= (ate ?? Fim)).ToDictionary(i => Ini.AddDays(i), _ => mm);
        return SerieIndice.Montar(Ini, ate ?? Fim, principal, new HashSet<DateOnly>(), _ => satelite ? mm : null, 1m, false);
    }

    private static DeterminacaoIndice? Det(IReadOnlyList<DiaIndice> s, DateOnly hoje) => SerieIndice.Determinar(s, Ini, Fim, Normal, Normal, Fixtures.Tabela, Regras, hoje);

    [Theory]
    [InlineData(5, 5, true)]    // 5 dias seguidos: no limite
    [InlineData(6, 6, false)]   // 6 seguidos
    [InlineData(15, 1, true)]   // 9,9 % espalhados
    [InlineData(16, 1, false)]  // 10,6 %
    public void Qualidade_FaltasEFalhaSeguida(int dias, int bloco, bool serve)
    {
        var q = SerieIndice.Qualidade(Serie(90m, i => i % (bloco * 2) < bloco && i / (bloco * 2) * bloco + i % (bloco * 2) < dias), Regras);
        Assert.Equal((dias, bloco), (q.EmFalta, q.MaiorFalhaDias));
        Assert.Equal(serve, q.Problemas.Count == 0);
    }

    [Fact]
    public void Qualidade_MaisDe25PorCentoPreenchido_ESemValorEmNenhumaFonte()
    {
        var q = SerieIndice.Qualidade(Serie(90m, i => i % 3 == 0), Regras);
        Assert.Contains(q.Problemas, p => p.Contains("preenchidos com satélite"));
        var sem = SerieIndice.Qualidade(Serie(90m, i => i == 10, satelite: false), Regras);
        Assert.Contains("1 dia não tem valor", Assert.Single(sem.Problemas)); // em falta nunca é zero
    }

    [Fact]
    public void Preenchimento_UsaOSateliteCalibrado_PelasMediasDecendiais()
    {
        // A estação mede 30 % mais do que o satélite; um decêndio incompleto não conta.
        var estacao = Enumerable.Range(0, 59).ToDictionary(i => new DateOnly(2020, 1, 1).AddDays(i), _ => 1.3m);
        estacao.Remove(new DateOnly(2020, 1, 5));
        var factor = SerieIndice.FactorDecendial(estacao, _ => 1m);
        Assert.Equal(1.3m, factor);
        var s = SerieIndice.Montar(Ini, Ini.AddDays(1), new Dictionary<DateOnly, decimal> { [Ini] = 5m }, new HashSet<DateOnly>(), _ => 2m, factor, false);
        Assert.Equal((OrigemDia.Preenchido, 2.6m, 2m), (s[1].Origem, s[1].Mm, s[1].ConfirmacaoMm));
    }

    [Fact]
    public void Quarentena_NaoConta()
    {
        Assert.True(SerieIndice.Implausivel(-1m, 300m));
        Assert.True(SerieIndice.Implausivel(300.1m, 300m));
        Assert.False(SerieIndice.Implausivel(300m, 300m));
        var s = SerieIndice.Montar(Ini, Ini, new Dictionary<DateOnly, decimal>(), new HashSet<DateOnly> { Ini }, _ => null, 1m, false);
        Assert.Equal((OrigemDia.Quarentena, (decimal?)null), (s[0].Origem, s[0].Mm));
    }

    [Fact]
    public void Excesso_DeterminaSeAntesDoFim_SecaNao()
    {
        var hoje = Fim.AddDays(-5);
        Assert.Null(Det(Serie(50m, ate: hoje), hoje));
        var d = Det(Serie(165m, ate: hoje), hoje)!;
        Assert.Equal((FaseIndice.EmCurso, TipoEventoIndice.Excesso, 1), (d.Fase, d.Nivel!.Tipo, d.Nivel.Grau));
        Assert.Equal(hoje.AddDays(-10), d.Ate); // só dados com 10 dias
        Assert.Null(Det(Serie(145m, ate: hoje), hoje)); // 145 % no fim, mas os dias consolidados ainda não passam 140 %
        Assert.Equal(2, Det(Serie(50m), Fim.AddDays(10))!.Nivel!.Grau);
        Assert.Null(Det(Serie(50m), Fim.AddDays(9)));
    }

    [Fact]
    public void FimSemDados_EsperaAte30Dias_EDepoisUsaAConfirmacao()
    {
        var semFim = Serie(50m, i => i >= 140);
        Assert.Equal(FaseIndice.AguardaDados, SerieIndice.Fase(semFim, Ini, Fim, Regras, Fim.AddDays(30)));
        Assert.Null(Det(semFim, Fim.AddDays(30)));
        var d = Det(semFim, Fim.AddDays(31))!;
        Assert.Equal((FaseIndice.Contingencia, 302m, (decimal?)null), (d.Fase, d.ChuvaMm, d.ConfirmacaoIndicePct));
        Assert.Null(Det(Serie(50m, i => i >= 140, satelite: false), Fim.AddDays(31))); // sem nenhuma fonte não se decide
    }

    [Fact]
    public void Hash_MudaComQualquerValor()
    {
        var s = Serie(50m);
        var h = SerieIndice.Hash("F", "v", Normal, Normal, s);
        Assert.Equal(h, SerieIndice.Hash("F", "v", Normal, Normal, Serie(50m)));
        Assert.NotEqual(h, SerieIndice.Hash("F", "v", Normal, Normal, [s[0] with { Mm = s[0].Mm + 0.0001m }, .. s.Skip(1)]));
    }

    [Fact]
    public void RiscoBase_AssinalaIncoerencias_SemMudarNada()
    {
        NivelIndice moderada = new(TipoEventoIndice.Seca, 2, 60m, 50m), ligeira = new(TipoEventoIndice.Seca, 1, 75m, 25m);
        Assert.Contains("NDVI da parcela está normal", RiscoBaseCalculator.Avaliar(moderada, 0.02m, -0.15m, false));
        Assert.Null(RiscoBaseCalculator.Avaliar(moderada, -0.30m, -0.15m, false));
        Assert.Null(RiscoBaseCalculator.Avaliar(ligeira, 0.02m, -0.15m, false));
        Assert.Contains("NDVI da parcela está fraco", RiscoBaseCalculator.Avaliar(null, -0.30m, -0.15m, false));
        Assert.Contains("GGPEN", RiscoBaseCalculator.Avaliar(null, null, -0.15m, true));
        Assert.Null(RiscoBaseCalculator.Avaliar(null, null, -0.15m, false));
    }

    [Theory]
    [InlineData(TipoContaPagamento.MulticaixaExpress, "+244 923 000 101", true)]
    [InlineData(TipoContaPagamento.MulticaixaExpress, "823000101", false)]
    [InlineData(TipoContaPagamento.Iban, "AO06 0044 0000 6729 5030 1010 2", true)]
    [InlineData(TipoContaPagamento.Iban, "AO06 0044 0000 6729 5030 1010 3", false)]
    [InlineData(TipoContaPagamento.Iban, "PT50000201231234567890154", false)]
    public void ContaDePagamento_Formato(TipoContaPagamento tipo, string numero, bool valida) =>
        Assert.Equal(valida, ContaPagamentoCalculator.Erro(tipo, ContaPagamentoCalculator.Normalizar(tipo, numero)) is null);

    [Fact]
    public void Prazo_CincoDiasUteis() => Assert.Equal(new DateOnly(2027, 4, 16), ContaPagamentoCalculator.SomarDiasUteis(new DateOnly(2027, 4, 9), 5)); // sexta → sexta

    [Fact]
    public async Task Leitor_EstacaoComFalha_PreencheConfirmaEDizSimuladas()
    {
        var local = Guid.NewGuid();
        var estacao = Guid.NewGuid();
        var condicoes = Fixtures.Condicoes() with { Referencia = new(TipoFonteChuva.Estacao, "EST", "Estação", local, Provincia.Huila, -14.6, 15.7, 1, null, false, "teste"), FontePrincipal = "EST" };
        // Estação a 2 mm por dia em todos os dias, menos 3; satélite a 1 mm por dia.
        var falta = new[] { Ini.AddDays(20), Ini.AddDays(21), Ini.AddDays(22) };
        var riscos = Falso<IRiscoRepository>.Criar((m, a) => m switch
        {
            nameof(IRiscoRepository.SerieDiariaAsync) => Task.FromResult<IReadOnlyDictionary<DateOnly, decimal>>(Enumerable.Range(0, ((DateOnly)a[2]!).DayNumber - ((DateOnly)a[1]!).DayNumber + 1)
                .Select(((DateOnly)a[1]!).AddDays).Where(d => !falta.Contains(d)).ToDictionary(d => d, _ => 2m)),
            nameof(IRiscoRepository.VersaoSerieAsync) => Task.FromResult("v7"),
            _ => null
        });
        var camadas = Falso<ICamadasPiloto>.Criar((m, a) => m == nameof(ICamadasPiloto.ChuvaMensal) ? (decimal)DateTime.DaysInMonth((int)a[2]!, (int)a[3]!) : "chirps-teste");
        var leituras = new ObservacaoRepositorioFalso();
        var s = new SerieIndiceService(riscos, leituras, camadas, ComQualidade(), new RelogioFixo(Fim.AddDays(10)));
        var ev = await s.LerAsync(condicoes, estacao, Fim.AddDays(10), null, default);
        Assert.Equal(151, ev.Dias.Count);
        Assert.Equal(2m, ev.FactorCalibracao);
        Assert.All(falta, d => Assert.Equal((OrigemDia.Preenchido, 2m), (ev.Dias.Single(x => x.Data == d).Origem, ev.Dias.Single(x => x.Data == d).Mm)));
        Assert.InRange(SerieIndice.IndiceConfirmacao(ev.Dias, ev.NormalConfirmacaoMm)!.Value, 99m, 101m);
        Assert.Contains("INAMET v7", ev.Versao);
        Assert.False(ev.Simulada);

        leituras.Observacoes.Add(new ObservacaoChuva { EstacaoId = estacao, Data = falta[0], Milimetros = 900m, EmQuarentena = true });
        leituras.Observacoes.Add(new ObservacaoChuva { EstacaoId = estacao, Data = falta[1], Milimetros = 7m, Fonte = OrigemDados.Simulada });
        ev = await s.LerAsync(condicoes, estacao, Fim.AddDays(10), null, default);
        Assert.Equal((OrigemDia.Preenchido, OrigemDia.Principal), (ev.Dias.Single(x => x.Data == falta[0]).Origem, ev.Dias.Single(x => x.Data == falta[1]).Origem));
        Assert.True(ev.Simulada);
    }

    private static FontesObservacoesFalsos ComQualidade()
    {
        var p = Fixtures.Parametros();
        p.Parametros.AddRange(Infrastructure.Persistence.Seed.ParametrosActuariaisSeed.FechoDados);
        return p;
    }

    [Fact]
    public async Task Ingestao_ValorImplausivel_FicaEmQuarentena_ENaoSubstituiUmValido()
    {
        var est = new EstacaoMeteorologica { Nome = "E", Codigo = "E", Provincia = Provincia.Huila };
        var estacoes = new EstacaoRepositorioFalso();
        estacoes.Estacoes.Add(est);
        var obs = new ObservacaoRepositorioFalso();
        var proc = new EventoProcessor(estacoes, obs, new IngestaoChuvaIdempotenteTests.EventosFalsos(), new ApoliceRepositorioFalso(), new NotificacaoFalsa(),
            Falso<IFonteChuvaService>.Criar((_, _) => null), Falso<ICasoRegisto>.Criar((_, _) => null), new RelogioFixo(Ini.AddDays(5)), new UnitOfWorkFalso(), parametros: ComQualidade());
        Assert.True((await proc.ProcessarChuvaAsync(new ChuvaInametRequest(est.Id, Ini, 450m), OrigemDados.Inamet, default)).EmQuarentena);
        Assert.Empty(await obs.ListAsync(est.Id, Ini, Ini, default));
        var boa = await proc.ProcessarChuvaAsync(new ChuvaInametRequest(est.Id, Ini, 45m), OrigemDados.Inamet, default); // a correcção chega e conta
        Assert.False(boa.EmQuarentena);
        Assert.Equal(45m, Assert.Single(await obs.ListAsync(est.Id, Ini, Ini, default)).Milimetros);
        await Assert.ThrowsAsync<Domain.Exceptions.ConflitoException>(() => proc.ProcessarChuvaAsync(new ChuvaInametRequest(est.Id, Ini, -3m), OrigemDados.Inamet, default));
    }
}
