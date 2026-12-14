using CadeLabs.Application.Auditoria;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.Services;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;

namespace CadeLabs.Tests;

/// <summary>Papéis por região, consenso (Sombra não decide), troca de Principal sem código, calibração e comparação.</summary>
public class PapeisConsensoCalibracaoTests
{
    private static readonly DateOnly Inicio = new(2026, 11, 1);
    private static readonly DateOnly Fim = new(2026, 11, 10); // duas pêntadas

    /// <summary>Huíla com A (Principal), B (Confirmação) e S (Sombra), todas activas e provisórias. Valores em pêntadas no Lubango.</summary>
    private static (FontesObservacoesFalsos Repo, FonteDados A, FonteDados B, FonteDados S, LocalObservacao Local) Montar()
    {
        var repo = new FontesObservacoesFalsos();
        FonteDados Fonte(string codigo) => new()
        {
            Codigo = codigo, Nome = codigo, Estado = EstadoFonte.Provisoria, Activa = true,
            ResolucaoTemporal = Granularidade.Pentada, TipoAdapter = "ImportadorFicheiro"
        };
        var (a, b, s) = (Fonte("FONTE-A"), Fonte("FONTE-B"), Fonte("FONTE-S"));
        repo.Fontes.AddRange([a, b, s]);
        var local = new LocalObservacao { Codigo = "INAMET-LUBANGO", Tipo = TipoLocalObservacao.Estacao, Latitude = -14.9177, Longitude = 13.4925, Regiao = RegiaoClimatica.CentroSul };
        repo.Locais.Add(local);
        foreach (var (f, papel) in new[] { (a, PapelFonte.Principal), (b, PapelFonte.Confirmacao), (s, PapelFonte.Sombra) })
            repo.Atribuicoes.Add(new AtribuicaoFonte { Provincia = Provincia.Huila, RegiaoClimatica = RegiaoClimatica.CentroSul, FonteDadosId = f.Id, Papel = papel, Prioridade = 1 });

        var versao = new VersaoConjuntoDados { Versao = "v1", Estado = EstadoVersao.Final };
        repo.Versoes.Add(versao);
        void Obs(FonteDados f, int dia, decimal? mm) => repo.Observacoes.Add(new ObservacaoPrecipitacao
        {
            FonteDadosId = f.Id, VersaoId = versao.Id, LocalObservacaoId = local.Id, Granularidade = Granularidade.Pentada,
            Inicio = new DateOnly(2026, 11, dia), Fim = new DateOnly(2026, 11, dia + 4), Milimetros = mm,
            Qualidade = mm is null ? QualidadeObservacao.EmFalta : QualidadeObservacao.Actualizado
        });
        Obs(a, 1, 10m); Obs(a, 6, 20m);
        Obs(b, 1, 12m); Obs(b, 6, 18m);
        Obs(s, 1, 99m); Obs(s, 6, 0m);
        return (repo, a, b, s, local);
    }

    private static ConsensoService Consenso(FontesObservacoesFalsos repo) => new(repo, repo, repo, repo, repo);

    private static FonteDadosService Fontes(FontesObservacoesFalsos repo, AuditoriaFalsa auditoria) =>
        new(repo, repo, repo, repo, repo, repo, repo, auditoria, new ActorFalso(), new RelogioFixo(new DateOnly(2026, 6, 1)), new OpcoesObservacoes(), new UnitOfWorkFalso());

    [Fact]
    public async Task FonteEmSombra_EComparadaMasNaoAlteraOConsenso()
    {
        var (repo, _, _, s, local) = Montar();
        var com = await Consenso(repo).CalcularAsync(Provincia.Huila, local.Id, Inicio, Fim, CancellationToken.None);

        // Sem a sombra, o resultado tem de ser o mesmo.
        repo.Atribuicoes.RemoveAll(x => x.FonteDadosId == s.Id);
        var sem = await Consenso(repo).CalcularAsync(Provincia.Huila, local.Id, Inicio, Fim, CancellationToken.None);

        Assert.Equal([10m, 20m], com.Pentadas.Select(p => p.Milimetros));
        Assert.Equal(sem.Pentadas.Select(p => (p.Milimetros, p.Decisora!.FonteCodigo)), com.Pentadas.Select(p => (p.Milimetros, p.Decisora!.FonteCodigo)));
        var sombra = com.Pentadas[0].Outras.Single(o => o.Papel == PapelFonte.Sombra);
        Assert.Equal((99m, 89m), (sombra.Milimetros!.Value, sombra.Diferenca!.Value)); // aparece, com a diferença, mas não decide
        Assert.Contains("só se comparam", com.Pentadas[0].Explicacao);
    }

    [Fact]
    public async Task SombraComoUnicaFonteComValor_NaoDecide()
    {
        var (repo, a, _, _, local) = Montar();
        repo.Observacoes.RemoveAll(o => o.FonteDadosId == a.Id);
        repo.Atribuicoes.RemoveAll(x => x.Papel == PapelFonte.Confirmacao);

        var r = await Consenso(repo).CalcularAsync(Provincia.Huila, local.Id, Inicio, Fim, CancellationToken.None);

        Assert.All(r.Pentadas, p => Assert.Null(p.Milimetros));
        Assert.All(r.Pentadas, p => Assert.Null(p.Decisora));
    }

    [Fact]
    public async Task TrocarOPapelPrincipalEntreDuasFontes_MudaAFonteUsadaSemAlterarCodigo()
    {
        var (repo, a, b, _, local) = Montar();
        var auditoria = new AuditoriaFalsa();
        var antes = await Consenso(repo).CalcularAsync(Provincia.Huila, local.Id, Inicio, Fim, CancellationToken.None);

        var atribA = repo.Atribuicoes.Single(x => x.FonteDadosId == a.Id);
        var atribB = repo.Atribuicoes.Single(x => x.FonteDadosId == b.Id);
        await Fontes(repo, auditoria).AlterarPapelAtribuicaoAsync(atribA.Id, new AlterarPapelAtribuicaoRequest(PapelFonte.Confirmacao, "B passa a principal."), CancellationToken.None);
        await Fontes(repo, auditoria).AlterarPapelAtribuicaoAsync(atribB.Id, new AlterarPapelAtribuicaoRequest(PapelFonte.Principal, "B passa a principal."), CancellationToken.None);
        var depois = await Consenso(repo).CalcularAsync(Provincia.Huila, local.Id, Inicio, Fim, CancellationToken.None);

        Assert.All(antes.Pentadas, p => Assert.Equal("FONTE-A", p.Decisora!.FonteCodigo));
        Assert.All(depois.Pentadas, p => Assert.Equal("FONTE-B", p.Decisora!.FonteCodigo));
        Assert.Equal([12m, 18m], depois.Pentadas.Select(p => p.Milimetros));
        Assert.Equal(2, auditoria.Registos.Count(r => r.Accao == AccoesAuditoria.AlterarPapelAtribuicao));
    }

    [Fact]
    public async Task PrincipalSemValor_UsaAContingencia()
    {
        var (repo, a, b, _, local) = Montar();
        repo.Observacoes.Single(o => o.FonteDadosId == a.Id && o.Inicio.Day == 6).Milimetros = null;
        repo.Atribuicoes.Single(x => x.FonteDadosId == b.Id).Papel = PapelFonte.Contingencia;

        var r = await Consenso(repo).CalcularAsync(Provincia.Huila, local.Id, Inicio, Fim, CancellationToken.None);

        Assert.Equal(("FONTE-A", 10m), (r.Pentadas[0].Decisora!.FonteCodigo, r.Pentadas[0].Milimetros!.Value));
        Assert.Equal(("FONTE-B", PapelFonte.Contingencia, 18m), (r.Pentadas[1].Decisora!.FonteCodigo, r.Pentadas[1].Decisora!.Papel, r.Pentadas[1].Milimetros!.Value));
    }

    [Fact]
    public async Task FonteDesactivada_NaoEntraEmNada()
    {
        var (repo, a, _, _, local) = Montar();
        repo.Atribuicoes.Single(x => x.FonteDadosId == a.Id).Papel = PapelFonte.Desactivada;

        var r = await Consenso(repo).CalcularAsync(Provincia.Huila, local.Id, Inicio, Fim, CancellationToken.None);

        Assert.All(r.Pentadas, p => Assert.Null(p.Decisora));
        Assert.DoesNotContain(r.Pentadas.SelectMany(p => p.Outras), o => o.FonteCodigo == "FONTE-A");
    }

    [Fact]
    public async Task MudarPapel_ExigeMotivoERegistaAntesEDepois()
    {
        var (repo, a, _, _, _) = Montar();
        var auditoria = new AuditoriaFalsa();
        var atrib = repo.Atribuicoes.Single(x => x.FonteDadosId == a.Id);

        var semMotivo = await Assert.ThrowsAsync<ValidacaoException>(() =>
            Fontes(repo, auditoria).AlterarPapelAtribuicaoAsync(atrib.Id, new AlterarPapelAtribuicaoRequest(PapelFonte.Sombra, " "), CancellationToken.None));
        var r = await Fontes(repo, auditoria).AlterarPapelAtribuicaoAsync(atrib.Id,
            new AlterarPapelAtribuicaoRequest(PapelFonte.Sombra, "Erro medido acima do aceitável."), CancellationToken.None);

        Assert.Equal("MOTIVO_OBRIGATORIO", semMotivo.Codigo);
        Assert.Equal(PapelFonte.Sombra, r.Papel);
        Assert.False(r.Efectiva);
        Assert.Contains("sombra", r.Nota);
        var registo = Assert.Single(auditoria.Registos);
        Assert.Equal(AccoesAuditoria.AlterarPapelAtribuicao, registo.Accao);
        Assert.Equal(atrib.Id, registo.Id);
        Assert.Equal("Antes: FONTE-A em Huíla (R6 · Centro-Sul): Principal, prioridade 1. Depois: Sombra, prioridade 1. Motivo: Erro medido acima do aceitável.", registo.Detalhe);
    }

    [Fact]
    public async Task MudarParaUmPapelQueAFonteJaTemNaProvincia_ERecusado()
    {
        var (repo, a, _, _, _) = Montar();
        repo.Atribuicoes.Add(new AtribuicaoFonte { Provincia = Provincia.Huila, RegiaoClimatica = RegiaoClimatica.CentroSul, FonteDadosId = a.Id, Papel = PapelFonte.Contingencia, Prioridade = 1 });
        var atrib = repo.Atribuicoes.First(x => x.FonteDadosId == a.Id && x.Papel == PapelFonte.Principal);

        var ex = await Assert.ThrowsAsync<ValidacaoException>(() => Fontes(repo, new AuditoriaFalsa())
            .AlterarPapelAtribuicaoAsync(atrib.Id, new AlterarPapelAtribuicaoRequest(PapelFonte.Contingencia, "x"), CancellationToken.None));
        Assert.Equal("ATRIBUICAO_DUPLICADA", ex.Codigo);
    }

    [Theory]
    [InlineData(PapelFonte.Principal, true)]
    [InlineData(PapelFonte.Contingencia, true)]
    [InlineData(PapelFonte.Confirmacao, true)]
    [InlineData(PapelFonte.Sombra, false)]
    [InlineData(PapelFonte.Desactivada, false)]
    public void PapelSombraEDesactivada_NuncaSaoElegiveis(PapelFonte papel, bool esperado) =>
        Assert.Equal(esperado, ResolucaoFontes.Elegivel(new FonteDados { Estado = EstadoFonte.Homologada, Activa = true }, papel));

    // ---------------------------------------------------------------- calibração ----

    private static CalibracaoFonte Calibracao(Guid fonteId, EstadoCalibracao estado = EstadoCalibracao.Homologada,
        MetodoCalibracao metodo = MetodoCalibracao.FactorMultiplicativo, string parametros = "{ \"factor\": 1.08 }") => new()
    {
        FonteDadosId = fonteId, Regiao = RegiaoClimatica.CentroSul, Metodo = metodo, ParametrosJson = parametros,
        PeriodoReferenciaInicio = new(2010, 1, 1), PeriodoReferenciaFim = new(2020, 12, 31), Versao = "cal-v1", Estado = estado
    };

    [Fact]
    public void Calibracao_NaoAlteraOOriginal()
    {
        var fonte = Guid.NewGuid();
        var obs = new ObservacaoPrecipitacao { FonteDadosId = fonte, Milimetros = 12.5m };
        var cal = Calibracao(fonte);

        var r = CalibracaoCalculator.AplicarA(obs, cal);

        Assert.Equal(12.5m, obs.Milimetros); // o original nunca muda
        Assert.Equal(13.5m, obs.MilimetrosCalibrados);
        Assert.Equal(cal.Id, obs.CalibracaoId);
        Assert.Contains("× 1.08", r.Explicacao);
    }

    [Fact]
    public void Calibracao_FactorMultiplicativo_EPuraEGuardaQuatroCasas()
    {
        var a = CalibracaoCalculator.Calcular(MetodoCalibracao.FactorMultiplicativo, "{\"factor\": 1.0333}", 7.77m);
        var b = CalibracaoCalculator.Calcular(MetodoCalibracao.FactorMultiplicativo, "{\"factor\": 1.0333}", 7.77m);
        Assert.Equal(a, b);
        Assert.Equal(8.0287m, a.Milimetros); // 7.77 × 1.0333 = 8.028741 → 4 casas, metade para cima
    }

    [Fact]
    public void Calibracao_EmFaltaContinuaEmFalta() =>
        Assert.Null(CalibracaoCalculator.Calcular(MetodoCalibracao.FactorMultiplicativo, "{\"factor\": 2}", null).Milimetros);

    [Fact]
    public void Calibracao_RascunhoNaoSeAplica_QuantisNaoEstaImplementado_ParametrosInvalidosSaoRecusados()
    {
        var fonte = Guid.NewGuid();
        var obs = new ObservacaoPrecipitacao { FonteDadosId = fonte, Milimetros = 5m };

        Assert.Equal("CALIBRACAO_NAO_HOMOLOGADA", Assert.Throws<ValidacaoException>(() =>
            CalibracaoCalculator.AplicarA(obs, Calibracao(fonte, EstadoCalibracao.Rascunho))).Codigo);
        Assert.Equal("CALIBRACAO_DE_OUTRA_FONTE", Assert.Throws<ValidacaoException>(() =>
            CalibracaoCalculator.AplicarA(obs, Calibracao(Guid.NewGuid()))).Codigo);
        Assert.Equal("METODO_NAO_IMPLEMENTADO", Assert.Throws<ValidacaoException>(() =>
            CalibracaoCalculator.Calcular(MetodoCalibracao.MapeamentoPorQuantis, "{}", 5m)).Codigo);
        Assert.Equal("CALIBRACAO_PARAMETROS_INVALIDOS", Assert.Throws<ValidacaoException>(() =>
            CalibracaoCalculator.Calcular(MetodoCalibracao.FactorMultiplicativo, "{\"factor\": 0}", 5m)).Codigo);
        Assert.Null(obs.MilimetrosCalibrados);
        Assert.Equal(5m, obs.Milimetros);
    }

    [Fact]
    public async Task Consenso_UsaOValorCalibradoEDizQueEstaCalibrado()
    {
        var (repo, a, _, _, local) = Montar();
        var cal = Calibracao(a.Id, parametros: "{\"factor\": 1.5}");
        foreach (var o in repo.Observacoes.Where(o => o.FonteDadosId == a.Id)) CalibracaoCalculator.AplicarA(o, cal);

        var r = await Consenso(repo).CalcularAsync(Provincia.Huila, local.Id, Inicio, Fim, CancellationToken.None);

        Assert.Equal([15m, 30m], r.Pentadas.Select(p => p.Milimetros));
        Assert.All(r.Pentadas, p => Assert.True(p.Decisora!.Calibrado));
        Assert.Equal([10m, 20m], repo.Observacoes.Where(o => o.FonteDadosId == a.Id).Select(o => o.Milimetros));
    }

    // ---------------------------------------------------------------- comparação ----

    [Fact]
    public async Task Comparacao_DaMmDasDuasFontesDiferencaVies()
    {
        var (repo, a, b, _, _) = Montar();
        var r = await Fontes(repo, new AuditoriaFalsa()).CompararAsync(a.Id, b.Id, RegiaoClimatica.CentroSul, Inicio, Fim, CancellationToken.None);

        Assert.Equal(2, r.Linhas.Count);
        Assert.Equal((10m, 12m, -2m), (r.Linhas[0].MilimetrosA!.Value, r.Linhas[0].MilimetrosB!.Value, r.Linhas[0].Diferenca!.Value));
        Assert.Equal((20m, 18m, 2m), (r.Linhas[1].MilimetrosA!.Value, r.Linhas[1].MilimetrosB!.Value, r.Linhas[1].Diferenca!.Value));
        Assert.Equal(0m, r.Resumo.ViesMedio);
        Assert.Null(r.Resumo.Correlacao); // menos de 3 pares
        Assert.Equal(0, r.Resumo.PentadasEmFalta);
    }

    [Fact]
    public void ComparacaoCalculator_ViesCorrelacaoEEmFalta()
    {
        var pentadas = AgregacaoPentadas.Pentadas(new(2026, 11, 1), new(2026, 11, 30));
        IReadOnlyDictionary<DateOnly, ValorPentada> Serie(params decimal?[] mm) =>
            pentadas.Select((p, i) => new ValorPentada(p.Inicio, p.Fim, mm[i], false)).ToDictionary(v => v.Inicio);
        var a = new Dictionary<string, IReadOnlyDictionary<DateOnly, ValorPentada>> { ["L"] = Serie(10, 20, 30, 40, null, 60) };
        var b = new Dictionary<string, IReadOnlyDictionary<DateOnly, ValorPentada>> { ["L"] = Serie(12, 22, 32, 42, 50, 62) };

        var (linhas, resumo) = ComparacaoFontesCalculator.Comparar(["L"], pentadas, a, b);

        Assert.Equal(6, linhas.Count);
        Assert.Equal((6, 5, 1), (resumo.Pentadas, resumo.PentadasComparadas, resumo.PentadasEmFalta));
        Assert.Equal(-2.0m, resumo.ViesMedio);
        Assert.Equal(1.0, resumo.Correlacao); // B = A + 2: correlação perfeita, viés −2 mm
    }

    [Fact]
    public void Agregacao_DiasSomamSoQuandoAPentadaEstaCompleta()
    {
        var versao = Guid.NewGuid();
        var estados = new Dictionary<Guid, EstadoVersao> { [versao] = EstadoVersao.Preliminar };
        ObservacaoPrecipitacao Dia(int d, decimal? mm) => new()
        { VersaoId = versao, Granularidade = Granularidade.Diaria, Inicio = new(2026, 11, d), Fim = new(2026, 11, d), Milimetros = mm };
        var obs = new[] { Dia(1, 1), Dia(2, 2), Dia(3, 3), Dia(4, 0), Dia(5, 4), Dia(6, 1), Dia(7, null), Dia(8, 1), Dia(9, 1), Dia(10, 1), Dia(11, 5) };

        var r = AgregacaoPentadas.Agregar(obs, estados, AgregacaoPentadas.Pentadas(new(2026, 11, 1), new(2026, 11, 15)), usarCalibrados: false);

        Assert.Equal(10m, r[new(2026, 11, 1)].Milimetros);
        Assert.Null(r[new(2026, 11, 6)].Milimetros);  // dia 7 em falta: a pêntada fica em falta, nunca soma parcial
        Assert.Null(r[new(2026, 11, 11)].Milimetros); // só um dos cinco dias existe
    }

    [Fact]
    public void Agregacao_VersaoFinalGanhaAPreliminar()
    {
        var (prelim, final) = (Guid.NewGuid(), Guid.NewGuid());
        var estados = new Dictionary<Guid, EstadoVersao> { [prelim] = EstadoVersao.Preliminar, [final] = EstadoVersao.Final };
        ObservacaoPrecipitacao P(Guid v, decimal mm, int minutos) => new()
        { VersaoId = v, Granularidade = Granularidade.Pentada, Inicio = new(2026, 11, 1), Fim = new(2026, 11, 5), Milimetros = mm, IngeridaEm = new DateTime(2026, 12, 1).AddMinutes(minutos) };

        var r = AgregacaoPentadas.Agregar([P(final, 7, 0), P(prelim, 9, 10)], estados, AgregacaoPentadas.Pentadas(new(2026, 11, 1), new(2026, 11, 5)), false);

        Assert.Equal(7m, r[new(2026, 11, 1)].Milimetros);
    }
}
