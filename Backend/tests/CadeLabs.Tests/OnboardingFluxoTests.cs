using System.Text;
using System.Text.Json;
using CadeLabs.Application.Auditoria;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.Services;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;

namespace CadeLabs.Tests;

/// <summary>
/// Fluxo do onboarding com repositórios em memória: receber → inspeccionar → corrigir mapeamento → validar (em seco)
/// → aceitar (sombra) → reverter. Importar duas vezes é idempotente; um lote revertido não deixa rasto nas decisões;
/// uma fonte em sombra não decide.
/// </summary>
public class OnboardingFluxoTests
{
    private static readonly DateOnly Inicio = new(2026, 11, 1);
    private static readonly DateOnly Fim = new(2026, 11, 5);

    private sealed record Montagem(FontesObservacoesFalsos Repo, AuditoriaFalsa Auditoria, OnboardingFonteService Onboarding,
        FonteDadosService Fontes, ConsensoService Consenso);

    private static Montagem Montar()
    {
        var repo = new FontesObservacoesFalsos();
        var auditoria = new AuditoriaFalsa();
        var uow = new UnitOfWorkFalso();
        var relogio = new RelogioFixo(new DateOnly(2026, 12, 14));
        var opcoes = new OpcoesObservacoes();
        var ingestao = ContratoV1Teste.Servico(repo, auditoria, uow, opcoes: opcoes);
        var actor = new ActorFalso();
        var onboarding = new OnboardingFonteService(repo, repo, repo, repo, repo, repo, repo, ingestao, ContratoV1Teste.Adaptadores(opcoes),
            ContratoV1Teste.Contratos(), auditoria, actor, relogio, opcoes, new OpcoesOnboarding(), uow);
        var fontes = new FonteDadosService(repo, repo, repo, repo, repo, repo, repo, auditoria, actor, relogio, opcoes, uow);
        return new Montagem(repo, auditoria, onboarding, fontes, new ConsensoService(repo, repo, repo, repo, repo));
    }

    /// <summary>Cinco dias (uma pêntada) numa estação nova da Huíla, num formato que o sistema nunca viu.</summary>
    private static readonly byte[] Ficheiro = Encoding.UTF8.GetBytes(
        "Posto;Dia;Chuva (mm)\nLUB01;01/11/2026;4,0\nLUB01;02/11/2026;0\nLUB01;03/11/2026;12,5\nLUB01;04/11/2026;-999\nLUB01;05/11/2026;3,5\n");

    private const string MapeamentoCorrecto = """
        {
          "separador": ";", "decimal": ",", "layout": "Longo",
          "colunas": { "estacao": "Posto", "data": "Dia", "valor": "Chuva (mm)" },
          "formatoData": "dd/MM/yyyy", "unidade": "mm", "codigosEmFalta": ["", "-999"],
          "versaoConjunto": "evento",
          "estacoes": { "LUB01": { "codigo": "EVT-LUBANGO", "latitude": -14.9177, "longitude": 13.4925, "provincia": "Huila" } }
        }
        """;

    private static async Task<(Montagem M, Guid FonteId, Guid LoteId, Guid MapeamentoId)> AteValidado(string? ficheiroMapeamento = null)
    {
        var m = Montar();
        var fonte = await m.Fontes.CriarAsync(new CriarFonteRequest("inamet-evento", "INAMET, entrega do evento", TipoFonteDados.Estacao,
            Granularidade.Diaria, "uso interno", null), CancellationToken.None);
        var lote = await m.Onboarding.ReceberAsync(fonte.Id, "chuva.csv", Ficheiro, CancellationToken.None);
        var insp = await m.Onboarding.InspeccionarAsync(lote.Id, CancellationToken.None);
        var corrigido = await m.Onboarding.CorrigirMapeamentoAsync(insp.MapeamentoProposto!.Id,
            new CorrigirMapeamentoRequest(null, JsonDocument.Parse(ficheiroMapeamento ?? MapeamentoCorrecto).RootElement, null, null,
                "Confirmado com o INAMET: mm, -999 é falta, LUB01 é o Lubango."), CancellationToken.None);
        var v = await m.Onboarding.ValidarAsync(lote.Id, null, CancellationToken.None);
        Assert.True(v.Relatorio.PodeAceitar, v.Relatorio.Resumo + " " + string.Join("; ", v.Relatorio.Verificacoes.Select(i => $"{i.Codigo}: {string.Join(" | ", i.Exemplos)}")));
        return (m, fonte.Id, lote.Id, corrigido.Id);
    }

    [Fact]
    public async Task Receber_GuardaOOriginalComHash_EmQuarentena_EORepetidoDevolveOMesmoLote()
    {
        var m = Montar();
        var fonte = await m.Fontes.CriarAsync(new CriarFonteRequest("NOVA", "Fonte nova", TipoFonteDados.Grelha, null, null, null), CancellationToken.None);
        Assert.Equal((EstadoFonte.Quarentena, PapelFonte.Sombra), (fonte.Estado, fonte.Papel));

        var a = await m.Onboarding.ReceberAsync(fonte.Id, "x.csv", Ficheiro, CancellationToken.None);
        var b = await m.Onboarding.ReceberAsync(fonte.Id, "outro-nome.csv", Ficheiro, CancellationToken.None);

        Assert.Equal(EstadoLote.EmQuarentena, a.Estado);
        Assert.Equal(a.Id, b.Id);
        Assert.True(a.Novo);
        Assert.False(b.Novo);
        Assert.Single(m.Repo.Lotes);
        Assert.Equal(Ficheiro, m.Repo.Ficheiros.Single().Conteudo); // original guardado tal como chegou
        Assert.Equal(64, a.HashSha256.Length);
        Assert.Equal($"ficheiros_recebidos/{a.HashSha256}", a.ArmazenamentoRef);
    }

    [Fact]
    public async Task Inspeccionar_ProporRascunho_ECorrigir_CriaNovaVersaoSemMudarAAnterior()
    {
        var m = Montar();
        var fonte = await m.Fontes.CriarAsync(new CriarFonteRequest("NOVA", "Fonte nova", TipoFonteDados.Estacao, null, null, null), CancellationToken.None);
        var lote = await m.Onboarding.ReceberAsync(fonte.Id, "x.csv", Ficheiro, CancellationToken.None);

        var insp = await m.Onboarding.InspeccionarAsync(lote.Id, CancellationToken.None);
        Assert.Equal(";", insp.Inspeccao.Separador);
        Assert.Equal("dd/MM/yyyy", insp.Inspeccao.FormatoData);
        Assert.Contains(insp.Inspeccao.CodigosFaltaSuspeitos, c => c.Codigo == "-999");
        Assert.Equal((1, EstadoMapeamento.Rascunho), (insp.MapeamentoProposto!.Versao, insp.MapeamentoProposto.Estado));
        var v1 = m.Repo.Mapeamentos.Single().ConfigJson;

        // Inspeccionar de novo não cria versões repetidas.
        await m.Onboarding.InspeccionarAsync(lote.Id, CancellationToken.None);
        Assert.Single(m.Repo.Mapeamentos);

        var v2 = await m.Onboarding.CorrigirMapeamentoAsync(insp.MapeamentoProposto.Id,
            new CorrigirMapeamentoRequest(null, JsonDocument.Parse(MapeamentoCorrecto).RootElement, null, null, "Coordenadas do INAMET."), CancellationToken.None);
        Assert.Equal(2, v2.Versao);
        Assert.Equal(v1, m.Repo.Mapeamentos.Single(x => x.Versao == 1).ConfigJson);
        Assert.Contains(m.Auditoria.Registos, r => r.Accao == AccoesAuditoria.CriarMapeamento && r.Detalhe.Contains("Coordenadas do INAMET."));

        var erro = await Assert.ThrowsAsync<ValidacaoException>(() => m.Onboarding.CorrigirMapeamentoAsync(v2.Id,
            new CorrigirMapeamentoRequest(null, JsonDocument.Parse("""{ "unidade": "galoes" }""").RootElement, null, null, "teste"), CancellationToken.None));
        Assert.Equal("MAPEAMENTO_INVALIDO", erro.Codigo);
        Assert.Equal(2, m.Repo.Mapeamentos.Count);
    }

    [Fact]
    public async Task Validar_EEmSeco_NaoEscreveObservacoes_EMostraFaltasENovasEstacoes()
    {
        var (m, _, loteId, mapeamentoId) = await AteValidado();
        var v = await m.Onboarding.ValidarAsync(loteId, null, CancellationToken.None);

        Assert.Empty(m.Repo.Observacoes);
        Assert.Empty(m.Repo.Locais);
        Assert.Equal(EstadoLote.Validado, v.Lote.Estado);
        Assert.Equal(mapeamentoId, v.Relatorio.MapeamentoId);
        Assert.Equal((5, 4, 1), (v.Relatorio.Observacoes, v.Relatorio.ComValor, v.Relatorio.EmFalta));
        Assert.Equal(5, v.Relatorio.AGravar);
        Assert.Equal(1, v.Relatorio.LocaisNovos);
        Assert.Contains(v.Relatorio.Verificacoes, i => i.Codigo == "ESTACAO_NOVA_POR_VALIDAR");
        Assert.Equal(80m, v.Relatorio.Completude.Single().Percentagem);
    }

    [Fact]
    public async Task MapeamentoErrado_NaoValida_ENaoSeAceita()
    {
        // Sem -999 nos códigos de falta: o valor negativo é um erro (nunca se corrige em silêncio).
        var (m, _, loteId, _) = await AteValidado();
        var errado = MapeamentoCorrecto.Replace("""["", "-999"]""", """[""]""");
        var mapa = m.Repo.Mapeamentos.OrderBy(x => x.Versao).Last();
        await m.Onboarding.CorrigirMapeamentoAsync(mapa.Id,
            new CorrigirMapeamentoRequest(null, JsonDocument.Parse(errado).RootElement, null, null, "teste"), CancellationToken.None);

        var v = await m.Onboarding.ValidarAsync(loteId, null, CancellationToken.None);
        Assert.False(v.Relatorio.PodeAceitar);
        Assert.Contains(v.Relatorio.Verificacoes, i => i.Codigo == "VALOR_NEGATIVO");
        Assert.Equal(EstadoLote.EmQuarentena, v.Lote.Estado);

        var e = await Assert.ThrowsAsync<ValidacaoException>(() => m.Onboarding.AceitarAsync(loteId, null, CancellationToken.None));
        Assert.Equal("LOTE_NAO_VALIDADO", e.Codigo);
        Assert.Empty(m.Repo.Observacoes);
    }

    [Fact]
    public async Task Aceitar_EscreveObservacoesLigadasAoLote_FonteEmSombra_EstacaoPorValidar()
    {
        var (m, fonteId, loteId, _) = await AteValidado();
        var r = await m.Onboarding.AceitarAsync(loteId, null, CancellationToken.None);

        Assert.Equal(EstadoLote.Aceite, r.Lote.Estado);
        Assert.Equal(5, r.Ingestao.Gravadas);
        Assert.Equal(1, r.Ingestao.EmFalta);
        Assert.All(m.Repo.Observacoes, o => Assert.Equal(loteId, o.LoteImportacaoId));
        Assert.Null(m.Repo.Observacoes.Single(o => o.Inicio == new DateOnly(2026, 11, 4)).Milimetros); // -999 → falta, não zero
        Assert.Equal(EstadoFonte.Sombra, m.Repo.Fontes.Single(f => f.Id == fonteId).Estado);
        var atribuicao = m.Repo.Atribuicoes.Single(a => a.FonteDadosId == fonteId);
        Assert.Equal((Provincia.Huila, PapelFonte.Sombra), (atribuicao.Provincia, atribuicao.Papel));
        var local = m.Repo.Locais.Single();
        Assert.Equal(("EVT-LUBANGO", EstadoLocalObservacao.PorValidar, Provincia.Huila), (local.Codigo, local.Estado, local.Provincia));
        Assert.Contains(m.Auditoria.Registos, a => a.Accao == AccoesAuditoria.AceitarLote);

        var confirmado = await m.Onboarding.ConfirmarLocalAsync(local.Id, new ConfirmarLocalRequest("Visto no terreno.", null, null, null), CancellationToken.None);
        Assert.Equal(EstadoLocalObservacao.Validado, confirmado.Estado);
        Assert.Contains(m.Auditoria.Registos, a => a.Accao == AccoesAuditoria.ConfirmarLocalObservacao && a.Detalhe.Contains("Visto no terreno."));
    }

    [Fact]
    public async Task ImportarDuasVezes_EIdempotente()
    {
        var (m, fonteId, loteId, _) = await AteValidado();
        await m.Onboarding.AceitarAsync(loteId, null, CancellationToken.None);
        var antes = m.Repo.Observacoes.Select(o => (o.Id, o.Milimetros)).ToList();

        var outraVez = await m.Onboarding.ReceberAsync(fonteId, "chuva (1).csv", Ficheiro, CancellationToken.None);
        var segunda = await m.Onboarding.AceitarAsync(outraVez.Id, null, CancellationToken.None);

        Assert.Equal(loteId, outraVez.Id);
        Assert.Equal((0, 5), (segunda.Ingestao.Gravadas, segunda.Ingestao.JaExistentes));
        Assert.Equal(antes, m.Repo.Observacoes.Select(o => (o.Id, o.Milimetros)).ToList());
        Assert.Single(m.Repo.Atribuicoes);
        Assert.Single(m.Repo.Locais);
    }

    [Fact]
    public async Task FonteEmSombra_NaoDecide()
    {
        var (m, _, loteId, _) = await AteValidado();
        await m.Onboarding.AceitarAsync(loteId, null, CancellationToken.None);
        var local = m.Repo.Locais.Single();

        var c = await m.Consenso.CalcularAsync(Provincia.Huila, local.Id, Inicio, Fim, CancellationToken.None);

        Assert.All(c.Pentadas, p => Assert.Null(p.Milimetros));
        Assert.All(c.Pentadas, p => Assert.Null(p.Decisora));
    }

    [Fact]
    public async Task LoteRevertido_NaoDeixaRastoNasDecisoes()
    {
        var (m, fonteId, loteId, _) = await AteValidado();
        await m.Onboarding.AceitarAsync(loteId, null, CancellationToken.None);
        var local = m.Repo.Locais.Single();
        m.Repo.Observacoes.Single(o => o.Milimetros is null).Milimetros = 1m; // simula a pêntada completa
        // Como se tivesse passado o gate: papel Principal e fonte Provisória.
        m.Repo.Atribuicoes.Single(a => a.FonteDadosId == fonteId).Papel = PapelFonte.Principal;
        m.Repo.Fontes.Single(f => f.Id == fonteId).Estado = EstadoFonte.Provisoria;

        var antes = await m.Consenso.CalcularAsync(Provincia.Huila, local.Id, Inicio, Fim, CancellationToken.None);
        Assert.Equal(21m, antes.Pentadas.Single().Milimetros); // 4 + 0 + 12,5 + 1 + 3,5

        var lote = await m.Onboarding.ReverterAsync(loteId, new MotivoRequest("Unidade por confirmar."), CancellationToken.None);
        var depois = await m.Consenso.CalcularAsync(Provincia.Huila, local.Id, Inicio, Fim, CancellationToken.None);

        Assert.Equal((EstadoLote.Revertido, 0), (lote.Estado, lote.ObservacoesGravadas));
        Assert.Empty(m.Repo.Observacoes);
        Assert.All(depois.Pentadas, p => Assert.Null(p.Milimetros));
        Assert.All(depois.Pentadas, p => Assert.Null(p.Decisora));
        Assert.Contains(m.Auditoria.Registos, a => a.Accao == AccoesAuditoria.ReverterLote && a.Detalhe.Contains("5 observações") && a.Detalhe.Contains("Unidade por confirmar."));
        Assert.Single(m.Repo.Ficheiros); // o original fica
    }

    [Fact]
    public async Task Reverter_SoApagaAsObservacoesDesseLote()
    {
        var (m, _, loteId, _) = await AteValidado();
        var outra = new ObservacaoPrecipitacao { FonteDadosId = Guid.NewGuid(), LocalObservacaoId = Guid.NewGuid(), Inicio = Inicio, Fim = Inicio, Milimetros = 7m };
        m.Repo.Observacoes.Add(outra);
        await m.Onboarding.AceitarAsync(loteId, null, CancellationToken.None);

        await m.Onboarding.ReverterAsync(loteId, new MotivoRequest("teste"), CancellationToken.None);

        Assert.Equal(outra, Assert.Single(m.Repo.Observacoes));
    }

    [Fact]
    public async Task ReverterOuRejeitar_SemMotivo_ERecusado()
    {
        var (m, _, loteId, _) = await AteValidado();
        await m.Onboarding.AceitarAsync(loteId, null, CancellationToken.None);
        var e = await Assert.ThrowsAsync<ValidacaoException>(() => m.Onboarding.ReverterAsync(loteId, new MotivoRequest(" "), CancellationToken.None));
        Assert.Equal("MOTIVO_OBRIGATORIO", e.Codigo);
        var r = await Assert.ThrowsAsync<ValidacaoException>(() => m.Onboarding.RejeitarAsync(loteId, new MotivoRequest("x"), CancellationToken.None));
        Assert.Equal("LOTE_ACEITE", r.Codigo);
    }

    [Fact]
    public async Task Reprocessar_ComOutroMapeamento_CriaNovaVersaoDoConjunto()
    {
        var (m, _, loteId, _) = await AteValidado();
        await m.Onboarding.AceitarAsync(loteId, null, CancellationToken.None);
        await m.Onboarding.ReverterAsync(loteId, new MotivoRequest("Reprocessar com hora de início corrigida."), CancellationToken.None);
        var ultimo = m.Repo.Mapeamentos.OrderBy(x => x.Versao).Last();
        var v3 = await m.Onboarding.CorrigirMapeamentoAsync(ultimo.Id,
            new CorrigirMapeamentoRequest(null, JsonDocument.Parse(MapeamentoCorrecto).RootElement, null, EstadoMapeamento.Homologado, "Homologado."), CancellationToken.None);

        var v = await m.Onboarding.ValidarAsync(loteId, v3.Id, CancellationToken.None);
        var r = await m.Onboarding.AceitarAsync(loteId, v3.Id, CancellationToken.None);

        Assert.Equal($"evento-m{v3.Versao}", v.Relatorio.VersaoConjunto);
        Assert.Equal(5, r.Ingestao.Gravadas);
        Assert.Equal(3, m.Repo.Mapeamentos.Count); // v1 (proposta), v2, v3: nenhuma se perde
        Assert.Equal(2, m.Repo.Versoes.Count);     // evento-m2 e evento-m3
    }

    [Fact]
    public async Task Canonico_SaidaDoExtractorPython_EIngeridaComoEsta()
    {
        // Ficheiro escrito por tools/extrair_para_canonico.py (xlsx → canónico): o .NET só ingere o canónico.
        var m = Montar();
        var fonte = await m.Fontes.CriarAsync(new CriarFonteRequest("INAMET-EVENTO", "INAMET", TipoFonteDados.Estacao, Granularidade.Diaria, null, null), CancellationToken.None);
        var lote = await m.Onboarding.ReceberAsync(fonte.Id, "canonico.csv", File.ReadAllBytes(OnboardingFicheirosTests.Caminho("canonico_extraido.csv")), CancellationToken.None);

        var insp = await m.Onboarding.InspeccionarAsync(lote.Id, CancellationToken.None);
        Assert.Equal(FormatoMapeamento.Canonico, insp.Inspeccao.Formato);
        Assert.Equal(FormatoMapeamento.Canonico, insp.MapeamentoProposto!.Formato);

        var v = await m.Onboarding.ValidarAsync(lote.Id, null, CancellationToken.None);
        Assert.True(v.Relatorio.PodeAceitar, string.Join("; ", v.Relatorio.Verificacoes.Select(i => $"{i.Codigo}: {string.Join(" | ", i.Exemplos)}")));
        var r = await m.Onboarding.AceitarAsync(lote.Id, null, CancellationToken.None);

        Assert.Equal((6, 2), (r.Ingestao.Gravadas, r.Ingestao.EmFalta));
        Assert.Equal(7.25m, m.Repo.Observacoes.Single(o => o.Inicio == new DateOnly(2026, 11, 2) && o.Milimetros > 1).Milimetros);
        Assert.All(m.Repo.Observacoes, o => Assert.Equal(lote.Id, o.LoteImportacaoId));
        Assert.Equal(2, m.Repo.Atribuicoes.Count); // Huíla e Huambo, em sombra
        Assert.All(m.Repo.Atribuicoes, a => Assert.Equal(PapelFonte.Sombra, a.Papel));
    }
}
