using CadeLabs.Application.Auditoria;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.Services;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Infrastructure.Persistence.Seed;

namespace CadeLabs.Tests;

/// <summary>
/// Gate de homologação: uma fonte só sai de sombra se a margem gravada cumprir os critérios em parâmetros actuariais.
/// Sem parâmetro: PARAMETRO_EM_FALTA. A decisão guarda o Id da margem; EntreFontes diz que mede discordância.
/// </summary>
public class GateHomologacaoTests
{
    private static (FontesObservacoesFalsos Repo, AuditoriaFalsa Auditoria, FonteDadosService Servico, FonteDados Fonte, AtribuicaoFonte Atribuicao) Montar(
        bool comParametros = true)
    {
        var repo = new FontesObservacoesFalsos();
        var fonte = new FonteDados { Codigo = "NOVA", Nome = "Nova", Tipo = TipoFonteDados.Grelha, Papel = PapelFonte.Sombra, Estado = EstadoFonte.Sombra,
            Activa = true, ResolucaoTemporal = Granularidade.Diaria, TipoAdapter = "ImportadorFicheiro" };
        repo.Fontes.Add(fonte);
        var atribuicao = new AtribuicaoFonte { Provincia = Provincia.Huila, RegiaoClimatica = RegiaoClimatica.CentroSul, FonteDadosId = fonte.Id, Papel = PapelFonte.Sombra, Prioridade = 1 };
        repo.Atribuicoes.Add(atribuicao);
        if (comParametros) repo.Parametros.AddRange(ParametrosActuariaisSeed.Iniciais);
        var auditoria = new AuditoriaFalsa();
        var servico = new FonteDadosService(repo, repo, repo, repo, repo, repo, repo, auditoria, new ActorFalso(),
            new RelogioFixo(new DateOnly(2026, 12, 14)), new OpcoesObservacoes(), new UnitOfWorkFalso());
        return (repo, auditoria, servico, fonte, atribuicao);
    }

    private static MargemErroFonte Margem(FonteDados f, decimal vies = 1.2m, decimal eam = 6.0m, decimal correlacao = 0.82m, decimal completude = 92m,
        int n = 48, ReferenciaMargem referencia = ReferenciaMargem.EstacaoINAMET, RegiaoClimatica regiao = RegiaoClimatica.CentroSul) => new()
    {
        FonteDadosId = f.Id, Regiao = regiao, ViesMedioMm = vies, EamMm = eam, RmseMm = eam + 2, Correlacao = correlacao, N = n,
        Referencia = referencia, PeriodoReferenciaInicio = new DateOnly(2025, 10, 1), PeriodoReferenciaFim = new DateOnly(2026, 3, 31),
        CompletudePct = completude, NumeroPentadas = 52, Metodo = "teste", CalculadoPor = "teste"
    };

    private static AlterarPapelAtribuicaoRequest Para(PapelFonte papel, Guid? margem = null) => new(papel, "Comparação com o INAMET concluída.", margem);

    [Fact]
    public async Task SemMargemGravada_MargemEmFalta()
    {
        var (_, _, s, _, a) = Montar();
        var e = await Assert.ThrowsAsync<ValidacaoException>(() => s.AlterarPapelAtribuicaoAsync(a.Id, Para(PapelFonte.Principal), CancellationToken.None));
        Assert.Equal("MARGEM_EM_FALTA", e.Codigo);
        Assert.Equal(PapelFonte.Sombra, a.Papel);
    }

    [Fact]
    public async Task SemParametros_ParametroEmFalta()
    {
        var (repo, _, s, f, a) = Montar(comParametros: false);
        repo.Margens.Add(Margem(f));
        var e = await Assert.ThrowsAsync<ValidacaoException>(() => s.AlterarPapelAtribuicaoAsync(a.Id, Para(PapelFonte.Confirmacao), CancellationToken.None));
        Assert.Equal("PARAMETRO_EM_FALTA", e.Codigo);
        Assert.Equal(5, e.Erros.Count);
        Assert.Equal(PapelFonte.Sombra, a.Papel);
    }

    [Fact]
    public async Task ParametroForaDaValidade_ParametroEmFalta()
    {
        var (repo, _, s, f, a) = Montar();
        repo.Margens.Add(Margem(f));
        repo.Parametros.Single(p => p.Codigo == Application.Parametros.CodigosParametros.GateEamMaxMm).ValidoAte = new DateOnly(2026, 6, 30);
        var e = await Assert.ThrowsAsync<ValidacaoException>(() => s.AlterarPapelAtribuicaoAsync(a.Id, Para(PapelFonte.Principal), CancellationToken.None));
        Assert.Equal("PARAMETRO_EM_FALTA", e.Codigo);
    }

    [Fact]
    public async Task MargemQueNaoCumpre_GateNaoCumprido_PorCriterio()
    {
        var (repo, _, s, f, a) = Montar();
        repo.Margens.Add(Margem(f, eam: 14.0m, correlacao: 0.55m));
        var e = await Assert.ThrowsAsync<ValidacaoException>(() => s.AlterarPapelAtribuicaoAsync(a.Id, Para(PapelFonte.Principal), CancellationToken.None));
        Assert.Equal("GATE_NAO_CUMPRIDO", e.Codigo);
        Assert.Equal(["FONTE_GATE_CORRELACAO_MIN", "FONTE_GATE_EAM_MAX_MM"], e.Erros.Keys.Order());
        Assert.Equal((PapelFonte.Sombra, EstadoFonte.Sombra), (a.Papel, f.Estado));
    }

    [Fact]
    public async Task MargemQueCumpre_MudaOPapel_GuardaAMargem_FonteProvisoria_EAudita()
    {
        var (repo, aud, s, f, a) = Montar();
        var margem = Margem(f);
        repo.Margens.Add(margem);

        var r = await s.AlterarPapelAtribuicaoAsync(a.Id, Para(PapelFonte.Principal), CancellationToken.None);

        Assert.Equal(PapelFonte.Principal, r.Papel);
        Assert.Equal(margem.Id, a.MargemErroFonteId);
        Assert.Equal(EstadoFonte.Provisoria, f.Estado);
        var detalhe = aud.Registos.Single(x => x.Accao == AccoesAuditoria.AlterarPapelAtribuicao).Detalhe;
        Assert.Contains(margem.Id.ToString(), detalhe);
        Assert.Contains("provisório", detalhe);
        Assert.Contains("Comparação com o INAMET concluída.", detalhe);
        Assert.Contains("erro face ao solo", detalhe);
    }

    [Fact]
    public async Task ReferenciaEntreFontes_OMotivoDizQueEDiscordancia()
    {
        var (repo, aud, s, f, a) = Montar();
        repo.Margens.Add(Margem(f, referencia: ReferenciaMargem.EntreFontes));
        await s.AlterarPapelAtribuicaoAsync(a.Id, Para(PapelFonte.Confirmacao), CancellationToken.None);
        Assert.Contains("mede discordância com outra fonte estimada, não erro", aud.Registos.Single(x => x.Accao == AccoesAuditoria.AlterarPapelAtribuicao).Detalhe);
    }

    [Fact]
    public async Task MargemIndicada_DeOutraRegiao_Recusada()
    {
        var (repo, _, s, f, a) = Montar();
        var outra = Margem(f, regiao: RegiaoClimatica.Noroeste);
        repo.Margens.Add(outra);
        var e = await Assert.ThrowsAsync<ValidacaoException>(() => s.AlterarPapelAtribuicaoAsync(a.Id, Para(PapelFonte.Principal, outra.Id), CancellationToken.None));
        Assert.Equal("MARGEM_DE_OUTRA_REGIAO", e.Codigo);
    }

    [Fact]
    public async Task ParaSombraOuEntrePapeisQueJaDecidem_NaoPassaPeloGate()
    {
        var (_, _, s, _, a) = Montar(comParametros: false);
        a.Papel = PapelFonte.Confirmacao;
        var r = await s.AlterarPapelAtribuicaoAsync(a.Id, Para(PapelFonte.Sombra), CancellationToken.None);
        Assert.Equal(PapelFonte.Sombra, r.Papel);
    }

    [Fact]
    public void Calculadora_EstatisticaNula_NaoCumpre()
    {
        var f = new FonteDados { Codigo = "X" };
        var m = Margem(f);
        m.Correlacao = null;
        var p = ParametrosActuariaisSeed.Iniciais.ToDictionary(x => x.Codigo);
        var r = GateHomologacaoCalculator.Avaliar(m, p);
        Assert.False(r.Aprovado);
        Assert.Contains(r.Criterios, c => c.Codigo == "FONTE_GATE_CORRELACAO_MIN" && !c.Cumpre && c.Medido is null);
    }

    [Fact]
    public void Calculadora_ViesNegativo_UsaOValorAbsoluto()
    {
        var m = Margem(new FonteDados { Codigo = "X" }, vies: -3.5m);
        var r = GateHomologacaoCalculator.Avaliar(m, ParametrosActuariaisSeed.Iniciais.ToDictionary(x => x.Codigo));
        Assert.Contains(r.Criterios, c => c.Codigo == "FONTE_GATE_VIES_MAX_MM" && !c.Cumpre && c.Medido == 3.5m);
    }

    [Fact]
    public async Task CalcularMargem_GravaUmaLinhaComEamRmseECompletude()
    {
        // A (grelha) contra B (estação) em duas pêntadas no Lubango.
        var repo = new FontesObservacoesFalsos();
        FonteDados Fonte(string c, TipoFonteDados t) => new() { Codigo = c, Nome = c, Tipo = t, Estado = EstadoFonte.Provisoria, Activa = true,
            ResolucaoTemporal = Granularidade.Pentada, TipoAdapter = "ImportadorFicheiro" };
        var (a, b) = (Fonte("GRELHA", TipoFonteDados.Grelha), Fonte("ESTACOES", TipoFonteDados.Estacao));
        repo.Fontes.AddRange([a, b]);
        var local = new LocalObservacao { Codigo = "INAMET-LUBANGO", Tipo = TipoLocalObservacao.Estacao, Latitude = -14.9177, Longitude = 13.4925, Regiao = RegiaoClimatica.CentroSul };
        repo.Locais.Add(local);
        var versao = new VersaoConjuntoDados { Versao = "v1", Estado = EstadoVersao.Final };
        repo.Versoes.Add(versao);
        void Obs(FonteDados f, int dia, decimal mm) => repo.Observacoes.Add(new ObservacaoPrecipitacao
        {
            FonteDadosId = f.Id, VersaoId = versao.Id, LocalObservacaoId = local.Id, Granularidade = Granularidade.Pentada,
            Inicio = new DateOnly(2026, 11, dia), Fim = new DateOnly(2026, 11, dia + 4), Milimetros = mm, Qualidade = QualidadeObservacao.Actualizado
        });
        Obs(a, 1, 10m); Obs(a, 6, 20m);
        Obs(b, 1, 13m); Obs(b, 6, 16m);
        var aud = new AuditoriaFalsa();
        var s = new FonteDadosService(repo, repo, repo, repo, repo, repo, repo, aud, new ActorFalso(),
            new RelogioFixo(new DateOnly(2026, 12, 14)), new OpcoesObservacoes(), new UnitOfWorkFalso());

        var m = await s.CalcularMargemAsync(a.Id, b.Id, RegiaoClimatica.CentroSul, new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 10), CancellationToken.None);

        // Diferenças −3 e +4: viés 0,5; EAM 3,5; RMSE √12,5 = 3,5355 → 3,5; completude 100%.
        Assert.Equal((0.5m, 3.5m, 3.5m, 100m, 2), (m.ViesMedioMm, m.EamMm, m.RmseMm, m.CompletudePct, m.N));
        Assert.Equal((ReferenciaMargem.EstacaoINAMET, EstadoMargem.Proposta), (m.Referencia, m.Estado));
        Assert.Single(repo.Margens);
        Assert.Contains(aud.Registos, x => x.Accao == AccoesAuditoria.CalcularMargemFonte);
    }
}
