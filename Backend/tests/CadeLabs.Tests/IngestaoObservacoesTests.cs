using System.Text;
using CadeLabs.Application.Adapters;
using CadeLabs.Application.Auditoria;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.Services;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Tests;

/// <summary>Ingestão de observações (contrato observacao_v1): idempotência, valores em falta, validação tudo-ou-nada.</summary>
public class IngestaoObservacoesTests
{
    private const string Cabecalho = "fonte,local,inicio,fim,mm,versao";

    private static (ObservacaoService Servico, FontesObservacoesFalsos Repo, AuditoriaFalsa Auditoria, UnitOfWorkFalso Uow) Montar(
        PerfilActor perfil = PerfilActor.FuncionarioNossa)
    {
        var repo = FontesObservacoesFalsos.ComDados();
        var auditoria = new AuditoriaFalsa();
        var uow = new UnitOfWorkFalso();
        var servico = new ObservacaoService(repo, repo, repo, repo, repo, auditoria, new ActorFalso(perfil),
            new RelogioFixo(new DateOnly(2026, 12, 14)), new OpcoesObservacoes(), uow);
        return (servico, repo, auditoria, uow);
    }

    private static byte[] Csv(params string[] linhas) => Encoding.UTF8.GetBytes(string.Join("\n", [Cabecalho, .. linhas]));

    [Fact]
    public async Task ImportarOMesmoCsvDuasVezes_NaoDuplica()
    {
        var (servico, repo, _, _) = Montar();
        var csv = Csv(
            "CHIRPS,INAMET-LUBANGO,2026-11-01,2026-11-01,12.5,v3-prelim",
            "CHIRPS,INAMET-LUBANGO,2026-11-02,2026-11-02,0,v3-prelim",
            "CHIRPS,INAMET-LUBANGO,2026-11-03,2026-11-03,,v3-prelim");

        var r1 = await servico.ImportarCsvAsync("a.csv", csv, CancellationToken.None);
        var r2 = await servico.ImportarCsvAsync("a.csv", csv, CancellationToken.None);

        Assert.Equal(3, r1.Gravadas);
        Assert.True(r1.FicheiroNovo);
        Assert.Equal(0, r2.Gravadas);
        Assert.Equal(3, r2.JaExistentes);
        Assert.False(r2.FicheiroNovo);
        Assert.Equal(3, repo.Observacoes.Count);
        Assert.Single(repo.Ficheiros);
        Assert.Single(repo.Versoes);
        Assert.Equal(r1.HashOrigem, r2.HashOrigem);
        Assert.Equal(64, r1.HashOrigem.Length);
    }

    [Fact]
    public async Task CelulaVazia_FicaEmFaltaENuncaZero()
    {
        var (servico, repo, _, _) = Montar();
        var r = await servico.ImportarCsvAsync("a.csv", Csv(
            "CHIRPS,INAMET-LUBANGO,2026-11-01,2026-11-01,,v3",
            "CHIRPS,INAMET-LUBANGO,2026-11-02,2026-11-02,NA,v3",
            "CHIRPS,INAMET-LUBANGO,2026-11-03,2026-11-03,0,v3"), CancellationToken.None);

        Assert.Equal(2, r.EmFalta);
        var vazia = repo.Observacoes.Single(o => o.Inicio.Day == 1);
        Assert.Null(vazia.Milimetros);
        Assert.Equal(QualidadeObservacao.EmFalta, vazia.Qualidade);
        Assert.Null(repo.Observacoes.Single(o => o.Inicio.Day == 2).Milimetros);
        // Zero medido é zero, e não "em falta".
        var zero = repo.Observacoes.Single(o => o.Inicio.Day == 3);
        Assert.Equal(0m, zero.Milimetros);
        Assert.Equal(QualidadeObservacao.Preliminar, zero.Qualidade);
    }

    [Fact]
    public async Task MesmoPeriodoComOutroValorNaMesmaVersao_ERecusadoENadaEGravado()
    {
        var (servico, repo, _, _) = Montar();
        await servico.ImportarCsvAsync("a.csv", Csv("CHIRPS,INAMET-LUBANGO,2026-11-01,2026-11-01,12.5,v3"), CancellationToken.None);

        var ex = await Assert.ThrowsAsync<ValidacaoException>(() => servico.ImportarCsvAsync("b.csv", Csv(
            "CHIRPS,INAMET-LUBANGO,2026-11-02,2026-11-02,4,v3",
            "CHIRPS,INAMET-LUBANGO,2026-11-01,2026-11-01,13,v3"), CancellationToken.None));

        Assert.Equal(ObservacaoService.CodigoImportacaoInvalida, ex.Codigo);
        Assert.Contains(ex.Erros, e => e.Key == "linha 3: mm" && e.Value[0].StartsWith("CONFLITO_MESMA_VERSAO"));
        Assert.Single(repo.Observacoes); // a linha boa (dia 2) também não foi gravada: tudo ou nada
    }

    [Fact]
    public async Task VersaoNovaDoMesmoPeriodo_EGravadaAoLado()
    {
        var (servico, repo, _, _) = Montar();
        await servico.ImportarCsvAsync("a.csv", Csv("CHIRPS,INAMET-LUBANGO,2026-11-01,2026-11-01,12.5,v3-prelim"), CancellationToken.None);
        repo.Versoes.Add(new() { FonteDadosId = repo.Fontes[0].Id, Versao = "v3-final", Estado = EstadoVersao.Final });

        var r = await servico.ImportarCsvAsync("b.csv", Csv("CHIRPS,INAMET-LUBANGO,2026-11-01,2026-11-01,13.1,v3-final"), CancellationToken.None);

        Assert.Equal(1, r.Gravadas);
        Assert.Equal(2, repo.Observacoes.Count);
        Assert.Equal(QualidadeObservacao.Actualizado, repo.Observacoes.Single(o => o.Milimetros == 13.1m).Qualidade);
    }

    [Fact]
    public async Task ErrosSaoListadosPorLinhaECampo_ComCodigosEstaveis()
    {
        var (servico, repo, _, _) = Montar();
        var ex = await Assert.ThrowsAsync<ValidacaoException>(() => servico.ImportarCsvAsync("a.csv", Csv(
            "XPTO,INAMET-LUBANGO,2026-11-01,2026-11-01,1,v1",
            "CHIRPS,NAO-EXISTE,2026-11-01,2026-11-01,1,v1",
            "CHIRPS,INAMET-LUBANGO,2026-11-01,2026-11-03,1,v1",
            "CHIRPS,INAMET-LUBANGO,2026-11-04,2026-11-04,-2,v1",
            "CHIRPS,INAMET-LUBANGO,2026-11-05,2026-11-05,1.23456,v1",
            "CHIRPS,INAMET-LUBANGO,2026-11-06,2026-11-06,2500,v1",
            "PENTADAS,INAMET-LUBANGO,2026-11-06,2026-11-06,1,v1"), CancellationToken.None));

        string Codigo(string chave) => ex.Erros[chave][0].Split(':')[0];
        Assert.Equal("FONTE_DESCONHECIDA", Codigo("linha 2: fonte"));
        Assert.Equal("LOCAL_DESCONHECIDO", Codigo("linha 3: local"));
        Assert.Equal("PERIODO_INVALIDO", Codigo("linha 4: fim"));
        Assert.Equal("MM_NEGATIVO", Codigo("linha 5: mm"));
        Assert.Equal("MM_CASAS_DECIMAIS", Codigo("linha 6: mm"));
        Assert.Equal("MM_FORA_DO_PLAUSIVEL", Codigo("linha 7: mm"));
        Assert.Equal("GRANULARIDADE_DIFERENTE_DA_FONTE", Codigo("linha 8: fim"));
        Assert.Empty(repo.Observacoes);
    }

    [Fact]
    public async Task FormatoInvalido_NaoChegaAoServico()
    {
        var (servico, _, _, _) = Montar();
        var ex = await Assert.ThrowsAsync<ValidacaoException>(() => servico.ImportarCsvAsync("a.csv",
            Encoding.UTF8.GetBytes("fonte;local;inicio;fim;mm;versao\nCHIRPS;INAMET-LUBANGO;01/11/2026;2026-11-01;1,5;v1"), CancellationToken.None));
        Assert.StartsWith("DATA_INVALIDA", ex.Erros["linha 2: inicio"][0]);
        Assert.StartsWith("MM_INVALIDO", ex.Erros["linha 2: mm"][0]);
    }

    [Fact]
    public async Task Importacao_FicaNaAuditoriaComOHash()
    {
        var (servico, _, auditoria, uow) = Montar();
        var r = await servico.ImportarCsvAsync("a.csv", Csv("CHIRPS,INAMET-LUBANGO,2026-11-01,2026-11-01,3,v1"), CancellationToken.None);
        var registo = Assert.Single(auditoria.Registos);
        Assert.Equal(AccoesAuditoria.ImportarObservacoes, registo.Accao);
        Assert.Contains(r.HashOrigem, registo.Detalhe);
        Assert.Equal(1, uow.Gravacoes);
    }

    [Fact]
    public async Task AgricultorNaoPodeImportar()
    {
        var (servico, _, _, _) = Montar(PerfilActor.Agricultor);
        await Assert.ThrowsAsync<AccaoNaoPermitidaException>(() =>
            servico.ImportarCsvAsync("a.csv", Csv("CHIRPS,INAMET-LUBANGO,2026-11-01,2026-11-01,3,v1"), CancellationToken.None));
    }

    [Fact]
    public async Task Listagem_ExplicaEmTextoSimplesEMantemOValorEmFalta()
    {
        var (servico, repo, _, _) = Montar();
        await servico.ImportarCsvAsync("a.csv", Csv(
            "CHIRPS,INAMET-LUBANGO,2026-11-01,2026-11-01,12.5,v3",
            "CHIRPS,INAMET-LUBANGO,2026-11-02,2026-11-02,,v3"), CancellationToken.None);

        var lista = await servico.ListAsync(repo.Locais[0].Id, new(2026, 11, 1), new(2026, 11, 30), CancellationToken.None);

        Assert.Equal(2, lista.Count);
        Assert.Equal("Chuva acumulada em 01/11/2026: 12,5 mm (CHIRPS v3, versão v3 (preliminar)).", lista[0].Explicacao);
        Assert.Null(lista[1].Milimetros);
        Assert.Contains("Não é contada como zero", lista[1].Explicacao);
    }

    [Theory]
    [InlineData("2026-11-01", "2026-11-01", Granularidade.Diaria)]
    [InlineData("2026-11-01", "2026-11-05", Granularidade.Pentada)]
    [InlineData("2026-11-26", "2026-11-30", Granularidade.Pentada)]
    [InlineData("2026-12-26", "2026-12-31", Granularidade.Pentada)]
    [InlineData("2027-02-26", "2027-02-28", Granularidade.Pentada)]
    [InlineData("2026-11-02", "2026-11-06", null)]
    [InlineData("2026-11-01", "2026-11-04", null)]
    [InlineData("2026-11-05", "2026-11-01", null)]
    [InlineData("2026-11-28", "2026-12-02", null)]
    public void PeriodoObservacao_ClassificaDiaEPentada(string inicio, string fim, Granularidade? esperado) =>
        Assert.Equal(esperado, PeriodoObservacao.Classificar(DateOnly.Parse(inicio), DateOnly.Parse(fim)));

    [Fact]
    public async Task FonteSimulada_DevolveOsCenariosDoLocalNoPeriodo()
    {
        var adaptador = new FonteSimuladaAdapter(new OpcoesFonteSimulada());
        var lubango = new Domain.Entities.LocalObservacao { Codigo = "INAMET-LUBANGO" };

        var obs = await adaptador.ObterObservacoesAsync(lubango, new(2026, 11, 1), new(2026, 11, 30), CancellationToken.None);
        var outro = await adaptador.ObterObservacoesAsync(new() { Codigo = "OUTRO" }, new(2026, 11, 1), new(2026, 11, 30), CancellationToken.None);

        Assert.Equal(30, obs.Count);
        Assert.Equal(74m, obs.Sum(o => o.Milimetros)); // Fase 1 da demo: 74 mm
        Assert.All(obs, o => Assert.Equal("SIMULADA", o.Fonte));
        Assert.Empty(outro);
    }

    [Fact]
    public async Task ImportadorFicheiro_FiltraPorLocalEPeriodo()
    {
        var csv = string.Join("\n", Cabecalho,
            "CHIRPS,INAMET-LUBANGO,2026-11-01,2026-11-01,1,v1",
            "CHIRPS,INAMET-LUBANGO,2026-12-01,2026-12-01,2,v1",
            "CHIRPS,INAMET-HUAMBO,2026-11-01,2026-11-01,3,v1");
        var adaptador = new ImportadorFicheiroAdapter(csv, new OpcoesObservacoes());

        var obs = await adaptador.ObterObservacoesAsync(new() { Codigo = "inamet-lubango" }, new(2026, 11, 1), new(2026, 11, 30), CancellationToken.None);

        Assert.Equal(1m, Assert.Single(obs).Milimetros);
    }
}
