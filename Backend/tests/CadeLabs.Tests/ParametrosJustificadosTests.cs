using CadeLabs.Application.Auditoria;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.Parametros;
using CadeLabs.Application.Services;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Infrastructure.Persistence.Seed;

namespace CadeLabs.Tests;

/// <summary>P3a: registo de parâmetros com origem, justificação, versões, importação CSV e ligações.</summary>
public class ParametrosJustificadosTests
{
    private const string Cab = "codigo,valor,unidade,estado,origem,justificacao,referencia";
    private static readonly string Limite1 = CodigosParametros.SecaLimitePct(1);

    private static (ParametroActuarialService S, FontesObservacoesFalsos Repo, AuditoriaFalsa Aud, UnitOfWorkFalso Uow) Novo()
    {
        var repo = new FontesObservacoesFalsos();
        repo.Parametros.AddRange(ParametrosActuariaisSeed.Iniciais);
        repo.Parametros.AddRange(ParametrosActuariaisSeed.Catalogo);
        repo.Parametros.AddRange(ParametrosActuariaisSeed.AnexoA);
        var aud = new AuditoriaFalsa();
        var uow = new UnitOfWorkFalso();
        return (new ParametroActuarialService(repo, aud, new ActorFalso(), uow), repo, aud, uow);
    }

    [Fact]
    public void Catalogo_NasceIlustrativo_ComJustificacaoPorEscrever_ECodigosUnicos()
    {
        var c = ParametrosActuariaisSeed.Catalogo;
        Assert.All(c, p => Assert.Equal((EstadoParametro.Ilustrativo, OrigemParametro.EquipaCadeLabs, 1), (p.Estado, p.OrigemTipo, p.Versao)));
        Assert.All(c, p => Assert.StartsWith("Por escrever", p.Justificacao));
        Assert.All(c, p => Assert.Empty(RegrasParametro.Validar(p)));
        var todos = c.Concat(ParametrosActuariaisSeed.Iniciais).Concat(ParametrosActuariaisSeed.AnexoA).Select(p => p.Codigo).ToList();
        Assert.Equal(todos.Count, todos.Distinct().Count());
        Assert.Contains(CodigosParametros.TaxaComercialMaxPct, todos);
        Assert.Contains(CodigosParametros.SecaLimitePct(3), todos);
    }

    [Fact]
    public async Task VersaoNova_NaoAlteraUmCalculoAntigo()
    {
        var (s, repo, _, _) = Novo();
        var simulacao = Guid.NewGuid();
        var p = repo.Parametros.Single(x => x.Codigo == Limite1);
        var avisos = await s.RegistarUsoAsync(TipoEntidadeParametro.Simulacao, simulacao, [p], null, CancellationToken.None);
        Assert.Contains(avisos, a => a.StartsWith(RegrasParametro.AvisoIlustrativo));

        await s.AlterarAsync(Limite1, new AlterarParametroRequest(60m, null, null, null, null, null, null, null, "Revisto"), CancellationToken.None);

        Assert.Equal((60m, 2), (p.Valor, p.Versao));
        var usado = Assert.Single(await s.UsadosAsync(TipoEntidadeParametro.Simulacao, simulacao, CancellationToken.None));
        Assert.Equal((75m, 1), (usado.Valor, usado.Versao));
        var versoes = await s.ListVersoesAsync(Limite1, CancellationToken.None);
        Assert.Equal([2, 1], versoes.Select(v => v.Versao));
        Assert.Equal([60m, 75m], versoes.Select(v => v.Valor));
    }

    private static AlterarRegrasSeguroRequest Regras(params AlteracaoRegraSeguro[] a) => new(a, "Revisão de preços");

    [Fact]
    public async Task RegrasSeguro_GravamEmConjunto_ESoValemParaOsSegurosSeguintes()
    {
        var (s, repo, aud, _) = Novo();
        var inicio = await s.RegrasSeguroAsync(default);
        Assert.Equal(CodigosParametros.Configuraveis.Count, inicio.Count);
        Assert.All(inicio, r => Assert.Equal(r.ValorInicial, r.Valor));
        var apoliceAntiga = DateTime.UtcNow;

        // Uma de cada vez a tabela ficava inválida (60 = 60); em conjunto é válida.
        var depois = await s.AlterarRegrasSeguroAsync(Regras(new(Limite1, 60m, 1), new(CodigosParametros.SecaLimitePct(2), 50m, 1),
            new(CodigosParametros.PagamentoPrazoDiasUteis, 8m, 1), new(CodigosParametros.PremioMinimoAoa, 5_000m, 1)), default);

        var limite = depois.Single(r => r.Codigo == Limite1);
        Assert.Equal((60m, 75m, 2), (limite.Valor, limite.ValorInicial, limite.Versao));
        Assert.Equal(1, depois.Single(r => r.Codigo == CodigosParametros.PremioMinimoAoa).Versao); // valor igual: não cria versão
        Assert.Equal(60m, (await RegrasSeguro.LerAsync(repo, DateOnly.FromDateTime(DateTime.UtcNow), default)).Tabela.Seca.First().LimitePct);

        var prazo = CodigosParametros.PagamentoPrazoDiasUteis;
        var hoje = DateOnly.FromDateTime(DateTime.UtcNow);
        var antiga = (await LeitorParametros.NaDataAsync(repo, [prazo], apoliceAntiga, hoje, default))[prazo];
        var nova = (await LeitorParametros.NaDataAsync(repo, [prazo], DateTime.UtcNow.AddMinutes(1), hoje, default))[prazo];
        Assert.Equal((5m, 1, 8m, 2), (antiga.Valor, antiga.Versao, nova.Valor, nova.Versao));
    }

    [Fact]
    public async Task RegrasSeguro_CombinacaoImpossivel_OuVersaoAntiga_NaoGravamNada()
    {
        var (s, repo, _, uow) = Novo();
        async Task Recusa(string campo, params AlteracaoRegraSeguro[] a) => Assert.Contains(campo,
            (await Assert.ThrowsAsync<ValidacaoException>(() => s.AlterarRegrasSeguroAsync(Regras(a), default))).Erros!.Keys);

        await Recusa("niveis", new AlteracaoRegraSeguro(Limite1, 60m), new AlteracaoRegraSeguro(CodigosParametros.PremioMinimoAoa, 9_000m));
        await Recusa("encargos", new(CodigosParametros.EncargoGestaoPct, 50m), new(CodigosParametros.EncargoDistribuicaoPct, 50m));
        await Recusa(CodigosParametros.VendaFechoDias, new AlteracaoRegraSeguro(CodigosParametros.VendaFechoDias, 10.5m));
        await Recusa(CodigosParametros.SerieAnoInicio, new AlteracaoRegraSeguro(CodigosParametros.SerieAnoInicio, 2000m));
        await Assert.ThrowsAsync<ConflitoException>(() => s.AlterarRegrasSeguroAsync(Regras(new AlteracaoRegraSeguro(CodigosParametros.PremioMinimoAoa, 9_000m, 7)), default));

        Assert.All(repo.Parametros, p => Assert.Equal(1, p.Versao));
        Assert.Empty(repo.VersoesParametros);
    }

    [Fact]
    public async Task Oficial_SemReferencia_ERejeitado()
    {
        var (s, _, _, _) = Novo();
        var e = await Assert.ThrowsAsync<ValidacaoException>(() => s.AlterarAsync(Limite1,
            new AlterarParametroRequest(65m, EstadoParametro.Oficial, null, null, null, null, null, null, "Tabela NOSSA"), CancellationToken.None));
        Assert.Equal(RegrasParametro.OficialSemReferencia, e.Codigo);

        // Fecho T4: o CSV já não define Oficial (só pela homologação).
        var r = await s.ImportarCsvAsync($"{Cab}\n{Limite1},65,% da normal,Oficial,NOSSA,Tabela 2027,", false, CancellationToken.None);
        Assert.False(r.Valida);
        Assert.Contains(r.Resultado.Single().Erros, x => x.StartsWith(ParametroActuarialService.EstadoSoPorHomologacao));
    }

    [Fact]
    public async Task Calibrado_SemMetodoNemPeriodo_ERejeitado()
    {
        var (s, _, _, _) = Novo();
        var e = await Assert.ThrowsAsync<ValidacaoException>(() => s.AlterarAsync(Limite1,
            new AlterarParametroRequest(65m, EstadoParametro.Calibrado, null, null, null, null, null, null, "Backtest"), CancellationToken.None));
        Assert.Equal(RegrasParametro.CalibradoSemMetodo, e.Codigo);
    }

    [Fact]
    public async Task Importar_DuasVezes_EIdempotente()
    {
        var (s, repo, aud, _) = Novo();
        var csv = $"{Cab}\n{Limite1},65,% da normal,Provisorio,NOSSA,\"Tabela oficial, anexo 2\",Tabela NOSSA 2027\n" +
                  $"{CodigosParametros.CotacaoValidadeDias},30,dias,Provisorio,NOSSA,Regra comercial,Tabela NOSSA 2027";

        var r1 = await s.ImportarCsvAsync(csv, true, CancellationToken.None);
        Assert.Equal((true, true, 2), (r1.Gravado, r1.Valida, r1.Alteradas));
        var p = repo.Parametros.Single(x => x.Codigo == Limite1);
        Assert.Equal((65m, EstadoParametro.Provisorio, 2, "Tabela oficial, anexo 2", OrigemParametro.NOSSA),
            (p.Valor, p.Estado, p.Versao, p.Justificacao, p.OrigemTipo));
        var versoes = repo.VersoesParametros.Count;
        var auditorias = aud.Registos.Count(x => x.Accao == AccoesAuditoria.ImportarParametrosActuariais);

        var r2 = await s.ImportarCsvAsync(csv, true, CancellationToken.None);
        Assert.Equal((true, 0), (r2.Gravado, r2.Alteradas));
        Assert.Equal(2, p.Versao);
        Assert.Equal(versoes, repo.VersoesParametros.Count);
        Assert.Equal(auditorias, aud.Registos.Count(x => x.Accao == AccoesAuditoria.ImportarParametrosActuariais));
    }

    [Fact]
    public async Task Importar_Simulado_MostraAntesEDepois_SemGravar()
    {
        var (s, repo, aud, uow) = Novo();
        var r = await s.ImportarCsvAsync($"{Cab}\n{Limite1},65,% da normal,Provisorio,NOSSA,Proposta da NOSSA,Ref 1", false, CancellationToken.None);
        var l = r.Resultado.Single();
        Assert.Equal((false, true, true), (r.Gravado, r.Valida, l.Alterada));
        Assert.Equal((true, 75m, 65m, "previa"), (l.Ok, l.ValorActual, l.ValorNovo, r.Modo));
        Assert.StartsWith("75 % da normal, provis", l.Antes);
        Assert.StartsWith("65 % da normal, provis", l.Depois);
        Assert.Equal(75m, repo.Parametros.Single(x => x.Codigo == Limite1).Valor);
        Assert.Empty(repo.VersoesParametros);
        Assert.Empty(aud.Registos);
        Assert.Equal(0, uow.Gravacoes);
    }

    [Fact]
    public async Task Importar_ValidaCodigoUnidadeEIntervalo_ENaoGravaNada()
    {
        var (s, repo, _, _) = Novo();
        var csv = $"{Cab}\nNAO_EXISTE,1,%,Provisorio,NOSSA,J,Ref\n{Limite1},65,mm,Provisorio,NOSSA,J,Ref\n" +
                  $"{CodigosParametros.SecaIndemnizacaoPct(1)},150,% do capital,Provisorio,NOSSA,J,Ref\n{CodigosParametros.CotacaoValidadeDias},20,dias,Provisorio,NOSSA,J,Ref";
        var r = await s.ImportarCsvAsync(csv, false, CancellationToken.None);
        Assert.False(r.Valida);
        Assert.Contains(r.Resultado[0].Erros, x => x.StartsWith("PARAMETRO_DESCONHECIDO"));
        Assert.Contains(r.Resultado[1].Erros, x => x.StartsWith("PARAMETRO_UNIDADE_DIFERENTE"));
        Assert.Contains(r.Resultado[2].Erros, x => x.StartsWith(RegrasParametro.ForaDoIntervalo));
        Assert.Empty(r.Resultado[3].Erros);

        var e = await Assert.ThrowsAsync<ValidacaoException>(() => s.ImportarCsvAsync(csv, true, CancellationToken.None));
        Assert.Equal(ParametroActuarialService.ImportacaoInvalida, e.Codigo);
        Assert.Equal(15m, repo.Parametros.Single(x => x.Codigo == CodigosParametros.CotacaoValidadeDias).Valor);
    }

    [Fact]
    public async Task Publicar_ComParametroIlustrativo_SemMotivo_Falha_ComMotivo_DaAviso()
    {
        var (s, repo, _, _) = Novo();
        var p = repo.Parametros.Single(x => x.Codigo == Limite1);
        var produto = Guid.NewGuid();
        var e = await Assert.ThrowsAsync<ValidacaoException>(() =>
            s.RegistarUsoAsync(TipoEntidadeParametro.Produto, produto, [p], null, CancellationToken.None));
        Assert.Equal(RegrasParametro.IlustrativoSemMotivo, e.Codigo);
        Assert.True(e.Erros.ContainsKey(Limite1));
        Assert.Empty(repo.Ligacoes);

        var avisos = await s.RegistarUsoAsync(TipoEntidadeParametro.Produto, produto, [p],
            new Dictionary<string, string> { [Limite1] = "Demonstração ao júri; a NOSSA ainda não enviou a tabela." }, CancellationToken.None);
        Assert.Single(avisos, a => a.StartsWith("PARAMETRO_ILUSTRATIVO:"));
        var l = Assert.Single(repo.Ligacoes);
        Assert.Equal((Limite1, 1, EstadoParametro.Provisorio), (l.ParametroCodigo, l.VersaoParametro, l.EstadoNaAltura));
        Assert.NotNull(l.MotivoNaoOficial);
    }

    [Fact]
    public void Publicar_SoComOficialECalibrado_NaoPedeMotivoNemAviso()
    {
        var p = new ParametroActuarial { Codigo = "X", Estado = EstadoParametro.Oficial, ReferenciaDocumento = "Ref" };
        var c = new ParametroActuarial { Codigo = "Y", Estado = EstadoParametro.Calibrado, Metodo = "m",
            PeriodoInicio = new DateOnly(2020, 1, 1), PeriodoFim = new DateOnly(2025, 1, 1) };
        Assert.Empty(RegrasParametro.ValidarPublicacao([p, c], null));
    }

    [Fact]
    public async Task ParametroEmFalta_DaPARAMETRO_EM_FALTA()
    {
        var repo = new FontesObservacoesFalsos();
        repo.Parametros.AddRange(ParametrosActuariaisSeed.Catalogo.Where(p => p.Codigo != CodigosParametros.CapitalMinAoa));
        var e = await Assert.ThrowsAsync<ValidacaoException>(() => LeitorParametros.ObterAsync(repo,
            [CodigosParametros.CapitalMinAoa, CodigosParametros.CapitalMaxAoa], new DateOnly(2026, 12, 16), CancellationToken.None));
        Assert.Equal(LeitorParametros.CodigoEmFalta, e.Codigo);
        Assert.True(e.Erros.ContainsKey(CodigosParametros.CapitalMinAoa));
        Assert.False(e.Erros.ContainsKey(CodigosParametros.CapitalMaxAoa));
    }

    [Fact]
    public void Incerteza_TemDeConterOValor()
    {
        var p = new ParametroActuarial { Codigo = "X", Valor = 10m, Unidade = "mm", IncertezaMin = 11m, IncertezaMax = 14m };
        Assert.Contains(RegrasParametro.Validar(p), x => x.StartsWith(RegrasParametro.IncertezaInvalida));
        p.IncertezaMin = 8m;
        Assert.Empty(RegrasParametro.Validar(p));
    }

    [Fact]
    public void Csv_PontoEVirgula_VirgulaDecimal_AspasEEstadoComAcento()
    {
        var l = CsvParametros.Ler("﻿codigo;valor;unidade;estado;origem;justificacao;referencia\r\n" +
                                  "seca_1_limite_pct;62,5;% da normal;Provisório;Equipa CadeLabs;\"Diz \"\"a\"\"; b\";\n\n");
        var x = Assert.Single(l);
        Assert.Empty(x.Erros);
        Assert.Equal((Limite1, 62.5m, EstadoParametro.Provisorio, OrigemParametro.EquipaCadeLabs, "Diz \"a\"; b", (string?)null),
            (x.Codigo, x.Valor, x.Estado, x.Origem, x.Justificacao, x.Referencia));
    }

    [Fact]
    public void Csv_SemColunas_DaCabecalhoInvalido_EValoresMausDaoErroNaLinha()
    {
        var e = Assert.Throws<ValidacaoException>(() => CsvParametros.Ler("codigo,valor\nA,1"));
        Assert.Equal(CsvParametros.CabecalhoInvalido, e.Codigo);
        var l = Assert.Single(CsvParametros.Ler($"{Cab}\nA,dez,mm,4,Vizinho,,"));
        Assert.Equal(3, l.Erros.Count);
    }

    [Fact]
    public async Task Pendentes_ListaIlustrativosEProvisorios_ComPergunta()
    {
        var (s, _, _, _) = Novo();
        var r = await s.PendentesAsync(CancellationToken.None);
        Assert.Equal(ParametrosActuariaisSeed.Catalogo.Count + ParametrosActuariaisSeed.Iniciais.Count + ParametrosActuariaisSeed.AnexoA.Count, r.Count);
        Assert.Equal(EstadoParametro.Ilustrativo, r[0].Estado);
        Assert.All(r, p => Assert.Contains("Qual é o valor oficial", p.Pergunta));

        // Fecho T4: Oficial só pela homologação (PUT), já não por CSV.
        await s.AlterarAsync(Limite1, new AlterarParametroRequest(65m, EstadoParametro.Oficial, "Tabela NOSSA", null, null, "Ref", null, null,
            "Homologado"), CancellationToken.None);
        Assert.DoesNotContain(await s.PendentesAsync(CancellationToken.None), p => p.Codigo == Limite1);
        Assert.Single(await s.ListAsync(EstadoParametro.Oficial, EscopoParametro.Global, CancellationToken.None));
    }
}
