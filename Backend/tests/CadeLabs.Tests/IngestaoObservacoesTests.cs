using System.Text;
using CadeLabs.Application.Auditoria;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Models;
using CadeLabs.Application.Services;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Regras;
using static CadeLabs.Tests.ContratoV1Teste;

namespace CadeLabs.Tests;

/// <summary>Ingestão de observações (contrato observacao_v1): idempotência, valores em falta, validação tudo-ou-nada.</summary>
public class IngestaoObservacoesTests
{
    private (ObservacaoService Servico, FontesObservacoesFalsos Repo, AuditoriaFalsa Auditoria, UnitOfWorkFalso Uow) Montar(
        PerfilActor perfil = PerfilActor.FuncionarioNossa)
    {
        var repo = _repo = FontesObservacoesFalsos.ComDados();
        var auditoria = new AuditoriaFalsa();
        var uow = new UnitOfWorkFalso();
        return (Servico(repo, auditoria, uow, perfil), repo, auditoria, uow);
    }

    private FontesObservacoesFalsos _repo = null!;

    /// <summary>Um CSV do contrato pela fonte CHIRPS, como faz POST /fontes/{id}/ingerir com o que o adaptador devolve.</summary>
    private Task<IngestaoObservacoesResponse> ImportarAsync(ObservacaoService servico, string nome, byte[] csv, CancellationToken ct) =>
        servico.IngerirDaFonteAsync(_repo.Fontes.Single(f => f.Codigo == "CHIRPS").Id, null, null, null, nome, csv, ct);

    /// <summary>O mesmo CSV com linhas de várias fontes, directo à ingestão.</summary>
    private static async Task<IngestaoObservacoesResponse> IngerirAsync(ObservacaoService servico, byte[] csv)
    {
        var leitura = await Adaptadores().Criar("ImportadorFicheiro").LerAsync(new PedidoLeitura(null, Encoding.UTF8.GetString(csv)), default);
        var contrato = Contratos().Obter(leitura.Contrato);
        return await servico.IngerirAsync(leitura.Documentos.Select(d => contrato.Converter(d).Observacao!).ToList(), Hash, default);
    }

    [Fact]
    public async Task ImportarOMesmoCsvDuasVezes_NaoDuplica()
    {
        var (servico, repo, _, _) = Montar();
        var csv = Csv(
            Linha("CHIRPS", "INAMET-LUBANGO", "2026-11-01", "2026-11-01", "12.5", "v3-prelim"),
            Linha("CHIRPS", "INAMET-LUBANGO", "2026-11-02", "2026-11-02", "0", "v3-prelim"),
            Linha("CHIRPS", "INAMET-LUBANGO", "2026-11-03", "2026-11-03", "", "v3-prelim"));

        var r1 = await ImportarAsync(servico, "a.csv", csv, CancellationToken.None);
        var r2 = await ImportarAsync(servico, "a.csv", csv, CancellationToken.None);

        Assert.Equal(3, r1.Gravadas);
        Assert.True(r1.FicheiroNovo);
        Assert.Equal("observacao_v1", r1.Contrato);
        Assert.Equal(0, r2.Gravadas);
        Assert.Equal(3, r2.JaExistentes);
        Assert.False(r2.FicheiroNovo);
        Assert.Equal(3, repo.Observacoes.Count);
        Assert.Single(repo.Ficheiros);
        Assert.Equal("observacao_v1", repo.Ficheiros[0].Contrato);
        Assert.Single(repo.Versoes);
        Assert.Equal(r1.HashOrigem, r2.HashOrigem);
        Assert.All(repo.Observacoes, o => Assert.Equal(Hash, o.HashBruto));
    }

    [Fact]
    public async Task MilimetrosNull_FicaEmFaltaENuncaZero()
    {
        var (servico, repo, _, _) = Montar();
        var r = await ImportarAsync(servico, "a.csv", Csv(
            Linha("CHIRPS", "INAMET-LUBANGO", "2026-11-01", "2026-11-01", "", "v3"),
            Linha("CHIRPS", "INAMET-LUBANGO", "2026-11-02", "2026-11-02", "NA", "v3"),
            Linha("CHIRPS", "INAMET-LUBANGO", "2026-11-03", "2026-11-03", "0", "v3")), CancellationToken.None);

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
    public async Task FimExcluido_UmDiaEPentadaGuardamOUltimoDiaIncluido()
    {
        var (servico, repo, _, _) = Montar();
        await IngerirAsync(servico, Csv(
            Linha("CHIRPS", "INAMET-LUBANGO", "2026-11-01", "2026-11-01", "1", "v3"),
            Linha("PENTADAS", "INAMET-LUBANGO", "2026-11-26", "2026-11-30", "7", "v1")));

        var dia = repo.Observacoes.Single(o => o.Granularidade == Granularidade.Diaria);
        var pentada = repo.Observacoes.Single(o => o.Granularidade == Granularidade.Pentada);
        Assert.Equal((new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 1)), (dia.Inicio, dia.Fim));
        Assert.Equal((new DateOnly(2026, 11, 26), new DateOnly(2026, 11, 30)), (pentada.Inicio, pentada.Fim));
    }

    [Fact]
    public async Task MesmoPeriodoComOutroValorNaMesmaVersao_ERecusadoENadaEGravado()
    {
        var (servico, repo, _, _) = Montar();
        await ImportarAsync(servico, "a.csv", Csv(Linha("CHIRPS", "INAMET-LUBANGO", "2026-11-01", "2026-11-01", "12.5", "v3")), CancellationToken.None);

        var ex = await Assert.ThrowsAsync<ValidacaoException>(() => ImportarAsync(servico, "b.csv", Csv(
            Linha("CHIRPS", "INAMET-LUBANGO", "2026-11-02", "2026-11-02", "4", "v3"),
            Linha("CHIRPS", "INAMET-LUBANGO", "2026-11-01", "2026-11-01", "13", "v3")), CancellationToken.None));

        Assert.Equal(ObservacaoService.CodigoImportacaoInvalida, ex.Codigo);
        Assert.Contains(ex.Erros, e => e.Key == "linha 3: milimetros" && e.Value[0].StartsWith("CONFLITO_MESMA_VERSAO"));
        Assert.Single(repo.Observacoes); // a linha boa (dia 2) também não foi gravada: tudo ou nada
    }

    [Fact]
    public async Task VersaoNovaDoMesmoPeriodo_EGravadaAoLado()
    {
        var (servico, repo, _, _) = Montar();
        await ImportarAsync(servico, "a.csv", Csv(Linha("CHIRPS", "INAMET-LUBANGO", "2026-11-01", "2026-11-01", "12.5", "v3-prelim")), CancellationToken.None);

        var r = await ImportarAsync(servico, "b.csv", Csv(
            Linha("CHIRPS", "INAMET-LUBANGO", "2026-11-01", "2026-11-01", "13.1", "v3-final", qualidade: "Actualizado")), CancellationToken.None);

        Assert.Equal(1, r.Gravadas);
        Assert.Equal(2, repo.Observacoes.Count);
        Assert.Equal(QualidadeObservacao.Actualizado, repo.Observacoes.Single(o => o.Milimetros == 13.1m).Qualidade);
    }

    [Fact]
    public async Task ErrosSaoListadosPorLinhaECampo_ComCodigosEstaveis()
    {
        var (servico, repo, _, _) = Montar();
        var ex = await Assert.ThrowsAsync<ValidacaoException>(() => IngerirAsync(servico, Csv(
            Linha("XPTO", "INAMET-LUBANGO", "2026-11-01", "2026-11-01", "1", "v1"),
            Linha("CHIRPS", "INAMET-LUBANGO", "2026-11-01", "2026-11-03", "1", "v1", granularidade: "Diaria"),
            Linha("CHIRPS", "INAMET-LUBANGO", "2026-11-05", "2026-11-05", "1.23456", "v1"),
            Linha("CHIRPS", "INAMET-LUBANGO", "2026-11-06", "2026-11-06", "2500", "v1"),
            Linha("PENTADAS", "INAMET-LUBANGO", "2026-11-06", "2026-11-06", "1", "v1"),
            Linha("CHIRPS", "INAMET-LUBANGO", "2026-11-01", "2026-11-05", "1", "v1", granularidade: "Diaria"),
            Linha("CHIRPS", "INAMET-LUBANGO", "2026-11-08", "2026-11-08", "1", "v1", lat: -9.0, lon: 14.0),
            Linha("CHIRPS", "FORA", "2026-11-09", "2026-11-09", "1", "v1", lat: 40.0, lon: -8.0))));

        string Codigo(string chave) => ex.Erros.TryGetValue(chave, out var v) ? v[0].Split(':')[0] : $"[sem {chave}; há: {string.Join(" | ", ex.Erros.Keys)}]";
        Assert.Equal("FONTE_DESCONHECIDA", Codigo("linha 2: fonte"));
        Assert.Equal("PERIODO_INVALIDO", Codigo("linha 3: fim"));
        Assert.Equal("MM_CASAS_DECIMAIS", Codigo("linha 4: milimetros"));
        Assert.Equal("MM_FORA_DO_PLAUSIVEL", Codigo("linha 5: milimetros"));
        Assert.Equal("GRANULARIDADE_DIFERENTE_DA_FONTE", Codigo("linha 6: granularidade"));
        Assert.Equal("GRANULARIDADE_INCOERENTE", Codigo("linha 7: granularidade"));
        Assert.Equal("LOCAL_DIFERENTE", Codigo("linha 8: local"));
        Assert.Equal("LOCAL_FORA_DE_ANGOLA", Codigo("linha 9: local"));
        Assert.Empty(repo.Observacoes);
    }

    [Fact]
    public async Task ForaDoEsquema_ERecusadoAntesDasRegras()
    {
        var (servico, repo, _, _) = Montar();
        var ex = await Assert.ThrowsAsync<ValidacaoException>(() => ImportarAsync(servico, "a.csv", Csv(
            Linha("CHIRPS", "INAMET-LUBANGO", "2026-11-04", "2026-11-04", "-2", "v1"),
            Linha("CHIRPS", "INAMET-LUBANGO", "2026-11-07", "2026-11-07", "", "v1", qualidade: "Preliminar"),
            Linha("CHIRPS", "INAMET-LUBANGO", "2026-11-08", "2026-11-08", "0", "v1", qualidade: "EmFalta")), CancellationToken.None));

        Assert.StartsWith("ESQUEMA_INVALIDO", ex.Erros["linha 2: milimetros"][0]); // mínimo 0
        Assert.Contains(ex.Erros, e => e.Key.StartsWith("linha 3") && e.Value[0].StartsWith("ESQUEMA_INVALIDO")); // null exige EmFalta
        Assert.Contains(ex.Erros, e => e.Key.StartsWith("linha 4") && e.Value[0].StartsWith("ESQUEMA_INVALIDO")); // EmFalta exige null, nunca 0
        Assert.Empty(repo.Observacoes);
    }

    [Fact]
    public async Task FormatoForaDoContrato_ERecusadoPeloEsquema()
    {
        var (servico, _, _, _) = Montar();
        // Separador ";" com vírgula decimal e data dd/MM/aaaa: o contrato só aceita ponto decimal e UTC ISO 8601.
        var linha = Linha("CHIRPS", "INAMET-LUBANGO", "2026-11-01", "2026-11-01", "MM", "v1")
            .Replace("2026-11-01T00:00:00Z", "01/11/2026").Replace(',', ';').Replace(";MM;", ";1,5;");
        var ex = await Assert.ThrowsAsync<ValidacaoException>(() =>
            ImportarAsync(servico, "a.csv", Encoding.UTF8.GetBytes($"{Cabecalho.Replace(',', ';')}\n{linha}"), CancellationToken.None));
        Assert.StartsWith("ESQUEMA_INVALIDO", ex.Erros["linha 2: inicio"][0]);
        Assert.StartsWith("ESQUEMA_INVALIDO", ex.Erros["linha 2: milimetros"][0]);
    }

    [Fact]
    public async Task CabecalhoAntigoDe6Colunas_ERecusadoComAsColunasDoContrato()
    {
        var (servico, _, _, _) = Montar();
        var ex = await Assert.ThrowsAsync<ValidacaoException>(() => ImportarAsync(servico, "a.csv",
            Encoding.UTF8.GetBytes("fonte,local,inicio,fim,mm,versao\nCHIRPS,INAMET-LUBANGO,2026-11-01,2026-11-01,1,v1"), CancellationToken.None));
        Assert.StartsWith("COLUNAS_EM_FALTA", ex.Erros["cabecalho"][0]);
    }

    [Fact]
    public async Task LocalNovo_ECriadoComRegiaoEAuditado()
    {
        var (servico, repo, auditoria, _) = Montar();
        var r = await ImportarAsync(servico, "a.csv", Csv(
            Linha("CHIRPS", "CHIRPS:-14.925:13.475", "2026-11-01", "2026-11-01", "2", "v3", tipo: "Celula", lat: -14.925, lon: 13.475),
            Linha("CHIRPS", "CHIRPS:-14.925:13.475", "2026-11-02", "2026-11-02", "3", "v3", tipo: "Celula", lat: -14.925, lon: 13.475)), CancellationToken.None);

        Assert.Equal(1, r.LocaisCriados);
        var celula = repo.Locais.Single(l => l.Codigo == "CHIRPS:-14.925:13.475");
        Assert.Equal(TipoLocalObservacao.Celula, celula.Tipo);
        Assert.Equal(RegiaoClimatica.CentroSul, celula.Regiao); // capital mais próxima: Lubango (Huíla, R6)
        Assert.Contains(auditoria.Registos, a => a.Accao == AccoesAuditoria.CriarLocalObservacao && a.Id == celula.Id);
        Assert.All(repo.Observacoes, o => Assert.Equal(celula.Id, o.LocalObservacaoId));
    }

    [Fact]
    public async Task Importacao_FicaNaAuditoriaComOHash()
    {
        var (servico, _, auditoria, uow) = Montar();
        var r = await ImportarAsync(servico, "a.csv", Csv(Linha("CHIRPS", "INAMET-LUBANGO", "2026-11-01", "2026-11-01", "3", "v1")), CancellationToken.None);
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
            ImportarAsync(servico, "a.csv", Csv(Linha("CHIRPS", "INAMET-LUBANGO", "2026-11-01", "2026-11-01", "3", "v1")), CancellationToken.None));
    }

    [Fact]
    public async Task Listagem_ExplicaEmTextoSimplesEMantemOValorEmFalta()
    {
        var (servico, repo, _, _) = Montar();
        await ImportarAsync(servico, "a.csv", Csv(
            Linha("CHIRPS", "INAMET-LUBANGO", "2026-11-01", "2026-11-01", "12.5", "v3"),
            Linha("CHIRPS", "INAMET-LUBANGO", "2026-11-02", "2026-11-02", "", "v3")), CancellationToken.None);

        var lista = await servico.ListAsync(repo.Locais[0].Id, new(2026, 11, 1), new(2026, 11, 30), CancellationToken.None);

        Assert.Equal(2, lista.Count);
        Assert.Equal("Chuva acumulada em 01/11/2026: 12,5 mm (CHIRPS v3, versão v3 (preliminar)).", lista[0].Explicacao);
        Assert.Equal(Hash, lista[0].HashBruto);
        Assert.Null(lista[1].Milimetros);
        Assert.Contains("Não é contada como zero", lista[1].Explicacao);
    }

    [Theory]
    [InlineData("2026-11-01", "2026-11-01", Granularidade.Diaria)]
    [InlineData("2026-11-01", "2026-11-05", Granularidade.Pentada)]
    [InlineData("2026-11-26", "2026-11-30", Granularidade.Pentada)]
    [InlineData("2026-12-26", "2026-12-31", Granularidade.Pentada)]
    [InlineData("2027-02-26", "2027-02-28", Granularidade.Pentada)]
    [InlineData("2026-11-01", "2026-11-10", Granularidade.Decada)]
    [InlineData("2026-11-11", "2026-11-20", Granularidade.Decada)]
    [InlineData("2026-12-21", "2026-12-31", Granularidade.Decada)]
    [InlineData("2027-02-21", "2027-02-28", Granularidade.Decada)]
    [InlineData("2026-11-02", "2026-11-06", null)]
    [InlineData("2026-11-01", "2026-11-04", null)]
    [InlineData("2026-11-05", "2026-11-01", null)]
    [InlineData("2026-11-28", "2026-12-02", null)]
    [InlineData("2026-11-21", "2026-11-29", null)]
    public void PeriodoObservacao_ClassificaDiaPentadaEDecada(string inicio, string fim, Granularidade? esperado) =>
        Assert.Equal(esperado, PeriodoObservacao.Classificar(DateOnly.Parse(inicio), DateOnly.Parse(fim)));
}
