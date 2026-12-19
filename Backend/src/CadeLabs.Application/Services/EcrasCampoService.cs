using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Seguranca;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

/// <summary>A10: ecrãs de início do agricultor (A01) e do inspector (I01), numa só chamada cada.</summary>
public interface IEcrasCampoService
{
    Task<InicioAgricultorResponse> InicioAgricultorAsync(Guid? agricultorId, CancellationToken ct);
    Task<InspectorInicioResponse> InspectorInicioAsync(Guid? inspectorId, CancellationToken ct);
}

public class EcrasCampoService(
    IAgricultorRepository agricultores,
    IFazendaRepository fazendas,
    IPropostaRepository propostas,
    ICasoRepository casos,
    INotificacaoRepository notificacoes,
    IPagamentoIndemnizacaoRepository pagamentos,
    ICarteiraService carteira,
    IClimaApoliceService clima,
    IConsultasPaineis consultas,
    IAcessoDadosService acesso,
    IActorContext actor,
    IClock clock) : IEcrasCampoService
{
    public const int DiasChuva = 30;

    public async Task<InicioAgricultorResponse> InicioAgricultorAsync(Guid? agricultorId, CancellationToken ct)
    {
        var id = actor.Perfil == PerfilActor.Agricultor ? actor.AgricultorId
            : agricultorId ?? throw new ValidacaoException("AGRICULTOR_OBRIGATORIO", "agricultorId", "Indique o agricultor.");
        if (id is not { } aid) throw new NotFoundException("Agricultor não encontrado.");
        await acesso.ExigirAsync(RecursoProtegido.Agricultor, aid, ct);
        var agricultor = await agricultores.GetByIdAsync(aid, ct) ?? throw new NotFoundException("Agricultor não encontrado.");

        var fazenda = (await fazendas.ListAsync(aid, ct)).OrderBy(f => f.CreatedAt).FirstOrDefault();
        var apolices = (await consultas.ApolicesAsync(new FiltroLista(1, 50, null, null), null, null, aid, ct)).Itens;
        // As arquivadas (modelo anterior) ficam só no histórico das apólices.
        var principal = apolices.Where(a => a.Apolice.Estado != EstadoApolice.Arquivada).OrderBy(a => a.Apolice.Estado switch
        {
            EstadoApolice.Activa => 0, EstadoApolice.AguardaPagamento => 1, _ => 2
        }).ThenByDescending(a => a.Apolice.CreatedAt).FirstOrDefault();

        ApoliceInicioResponse? apolice = null;
        ChuvaInicioResponse? chuva = null;
        IReadOnlyList<SerieDiariaPontoResponse> serie = [];
        if (principal is not null)
        {
            var a = principal.Apolice;
            var vig = await carteira.VigenciaAsync(a, ct);
            var cobertura = Domain.Regras.RegrasPaineis.EstadoCobertura(a.Estado, vig.Inicio, vig.Fim, clock.Hoje);
            apolice = new ApoliceInicioResponse(a.Id, a.Referencia, a.Numero, cobertura, cobertura.GetDescription(), a.Capital, vig);
            var c = await clima.ClimaAsync(a.Id, DiasChuva, ct);
            chuva = new ChuvaInicioResponse(c.Acumulado, c.DiasComDados, c.DiasJanela, c.Fonte, c.Aviso);
            serie = c.Serie;
        }

        // Indemnização mais recente (pagamento do evento mais recente com pagamento).
        IndemnizacaoInicioResponse? indemnizacao = null;
        var eventos = (await consultas.EventosAsync(new FiltroEventos(1, 10, null, null, null, null, null, null, null, null, aid), ct)).Itens;
        foreach (var e in eventos.OrderByDescending(x => x.Evento.CreatedAt))
        {
            if (await pagamentos.GetByEventoAsync(e.Evento.Id, ct) is not { } p) continue;
            indemnizacao = new IndemnizacaoInicioResponse(p.Valor, p.Estado.ToString(), p.Estado.GetDescription(), p.Referencia);
            break;
        }

        var notificacoesPorLer = (await notificacoes.ListAsync(aid, null, ct)).Count(n => !n.Lida);
        return new InicioAgricultorResponse(Saudacao(agricultor.Nome), fazenda is null ? null : new RefResponse(fazenda.Id, fazenda.Nome),
            Campanha(clock.Hoje), apolice, await ProximaAccaoAsync(aid, ct), chuva, indemnizacao, serie, notificacoesPorLer, clock.AgoraUtc);
    }

    public async Task<InspectorInicioResponse> InspectorInicioAsync(Guid? inspectorId, CancellationToken ct)
    {
        Guid id;
        if (actor.Perfil == PerfilActor.Inspector)
        {
            if (!Guid.TryParse(actor.Sub, out id)) throw new NotFoundException("Inspector não encontrado.");
        }
        else if (actor.Perfil is PerfilActor.Gestor or PerfilActor.Operador)
            id = inspectorId ?? throw new ValidacaoException("INSPECTOR_OBRIGATORIO", "inspectorId", "Indique o inspector.");
        else throw new NotFoundException("Inspector não encontrado.");

        var hoje = clock.Hoje;
        var linhas = await consultas.MissoesAsync(id, null, 500, ct);
        MissaoInspectorResumoResponse Resumo(LinhaMissao l) => new(l.Missao.Id, l.Missao.Referencia, l.Missao.Tipo, l.Missao.Estado,
            l.Contexto.ParcelaNome, l.Contexto.FazendaNome, l.Contexto.Provincia.GetDescription(), l.Missao.DataLimite, l.Missao.DataProposta,
            l.Missao.EstadoVisita, l.Missao.DataLimite <= hoje.AddDays(Domain.Regras.RegrasPaineis.DiasPrazoRelatorio), l.Missao.Objectivo);
        var activas = linhas.Where(l => l.Missao.Estado is EstadoMissao.Atribuida or EstadoMissao.EmCurso).ToList();
        var agendadas = activas.Where(l => l.Missao.EstadoVisita == EstadoVisita.Confirmada && l.Missao.DataProposta >= clock.AgoraUtc)
            .OrderBy(l => l.Missao.DataProposta).ToList();
        var rascunhos = linhas.Where(l => l.Missao.EstadoRelatorio is EstadoRelatorioMissao.Rascunho or EstadoRelatorioMissao.ComplementoPedido).ToList();

        var tarefas = new List<TarefaInspectorResponse>();
        foreach (var l in linhas)
        {
            var m = l.Missao;
            string? t = m.EstadoRelatorio == EstadoRelatorioMissao.ComplementoPedido ? "Responder ao pedido de complemento"
                : m.Estado is not (EstadoMissao.Atribuida or EstadoMissao.EmCurso) ? null
                : m.EstadoVisita is null or EstadoVisita.Recusada ? "Propor data de visita"
                : m.EstadoVisita == EstadoVisita.Reagendada ? "Confirmar a nova data pedida pelo agricultor"
                : m.EstadoVisita == EstadoVisita.Proposta ? null // à espera do agricultor
                : m.PreparacaoEm is null ? "Preparar a visita"
                : !RegrasMissaoCampo.VisitaFeita(m) ? "Fazer check-in na parcela"
                : "Enviar o relatório";
            if (t is not null) tarefas.Add(new TarefaInspectorResponse(m.Id, m.Referencia, t, m.DataLimite, l.Contexto.FazendaNome, m.DataProposta));
        }

        return new InspectorInicioResponse(activas.Count, activas.Select(Resumo).ToList(),
            activas.Select(Resumo).Where(r => r.Prioritaria).ToList(), agendadas.Count, agendadas.Select(Resumo).FirstOrDefault(),
            rascunhos.Count, tarefas.OrderBy(t => t.Prazo).Take(10).ToList(), clock.AgoraUtc);
    }

    private async Task<ProximaAccaoResponse?> ProximaAccaoAsync(Guid agricultorId, CancellationToken ct)
    {
        var missoes = (await consultas.MissoesAsync(null, agricultorId, 500, ct)).Select(l => l.Missao).ToList();
        var visita = missoes
            .FirstOrDefault(m => m.Estado is EstadoMissao.Atribuida or EstadoMissao.EmCurso && m.EstadoVisita == EstadoVisita.Proposta);
        if (visita is not null)
            return new ProximaAccaoResponse("ConfirmarVisita", "Confirmar a visita ao campo",
                $"O inspector propõe visitar a parcela a {visita.DataProposta:yyyy-MM-dd HH:mm} (UTC).", $"/api/v1/missoes/{visita.Id}/visita/responder");
        var lista = await propostas.ListAsync(agricultorId, ct);
        if (lista.FirstOrDefault(p => p.Estado == EstadoProposta.Aceite && missoes.Any(m => m.PropostaId == p.Id
                && m.EstadoRelatorio == EstadoRelatorioMissao.Aprovado)) is { } validada)
            return new ProximaAccaoResponse("PagarPremio", "Pagar o prémio", $"O inspector validou os dados da proposta {validada.Referencia}.",
                $"/api/v1/propostas/{validada.Id}/pagamento");
        if (lista.FirstOrDefault(p => p.Estado == EstadoProposta.PremioPendente) is { } pendente)
            return new ProximaAccaoResponse("PagarPremio", "Pagar o prémio", $"A proposta {pendente.Referencia} espera o pagamento do prémio.",
                $"/api/v1/propostas/{pendente.Id}/pagamento");
        if (lista.FirstOrDefault(p => p.Estado == EstadoProposta.Cotada) is { } cotada)
            return new ProximaAccaoResponse("AceitarCondicoes", "Aceitar as condições", $"A proposta {cotada.Referencia} está à espera da sua aceitação.",
                $"/api/v1/propostas/{cotada.Id}");
        var rascunho = (await casos.ListAsync(EstadoCaso.Rascunho, null, null, agricultorId, ct)).FirstOrDefault();
        if (rascunho is not null)
            return new ProximaAccaoResponse("SubmeterPedido", "Submeter o pedido", $"O pedido {rascunho.Caso.Numero} está em rascunho.",
                $"/api/v1/casos/{rascunho.Caso.Id}/submeter");
        return null;
    }

    /// <summary>"Bom dia, Nome" pela hora de Luanda (UTC+1).</summary>
    private string Saudacao(string nome)
    {
        var h = clock.AgoraUtc.AddHours(1).Hour;
        var primeiro = nome.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? nome;
        return $"{(h < 12 ? "Bom dia" : h < 19 ? "Boa tarde" : "Boa noite")}, {primeiro}";
    }

    /// <summary>Campanha agrícola de Angola: de Setembro a Agosto (ex.: 2026/2027).</summary>
    public static string Campanha(DateOnly hoje) => hoje.Month >= 9 ? $"{hoje.Year}/{hoje.Year + 1}" : $"{hoje.Year - 1}/{hoje.Year}";
}
