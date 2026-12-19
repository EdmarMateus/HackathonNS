using CadeLabs.Application.Auditoria;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Parametros;
using CadeLabs.Application.Seguranca;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

/// <summary>
/// Vistoria presencial antes da contratação: o agricultor aceita → a equipa da NOSSA é avisada → o Gestor atribui um Inspector → este marca
/// a visita, vai à fazenda e diz no relatório se os dados conferem. Se conferem, o prémio pode ser pago; se não, o Gestor pede complemento ou recusa.
/// </summary>
public interface IVistoriaPropostaService
{
    /// <summary>Avisa a equipa de que a proposta foi aceite (sem gravar: vai na mesma gravação da aceitação).</summary>
    Task AvisarAceitacaoAsync(Proposta proposta, CancellationToken ct);
    /// <summary>Null quando a proposta não precisa de vistoria (ainda não aceite, ou paga antes de esta regra existir).</summary>
    Task<VistoriaPropostaResponse?> ObterAsync(Proposta proposta, CancellationToken ct);
    Task AtribuirAsync(Guid propostaId, AtribuirVistoriaRequest request, CancellationToken ct);
    Task RecusarAsync(Guid propostaId, RecusarPropostaRequest request, CancellationToken ct);
    /// <summary>Dados validados: renova o prazo da proposta e avisa o agricultor de que já pode pagar (sem gravar).</summary>
    Task AposAprovacaoAsync(Missao missao, CancellationToken ct);
    Task<IReadOnlyList<NotificacaoEquipaResponse>> NotificacoesAsync(bool soPorLer, CancellationToken ct);
    Task<NotificacaoEquipaResponse> MarcarLidaAsync(Guid id, CancellationToken ct);
}

public class VistoriaPropostaService(
    IPropostaRepository propostas,
    IMissaoRepository missoes,
    IMissaoService missaoService,
    INotificacaoEquipaRepository avisos,
    INotificacaoService notificacoes,
    IUtilizadorRepository utilizadores,
    IParcelaRepository parcelas,
    IFazendaRepository fazendas,
    IAgricultorRepository agricultores,
    IParametroActuarialRepository parametros,
    IAuditoriaService auditoria,
    IActorContext actor,
    IClock clock,
    IUnitOfWork unitOfWork,
    IAvisosInspectorService avisosInspector) : IVistoriaPropostaService
{
    public const string JaAtribuida = "VISTORIA_JA_ATRIBUIDA";
    private const int LimiteAvisos = 50;

    /// <summary>Função pura: o estado da vistoria pela proposta e pela sua missão (as canceladas não contam).</summary>
    public static EstadoVistoria? Estado(Proposta p, Missao? m)
    {
        if (m is null || m.Estado == EstadoMissao.Cancelada)
            return p.Estado == EstadoProposta.Aceite ? EstadoVistoria.PorAtribuir : null;
        return m.EstadoRelatorio switch
        {
            EstadoRelatorioMissao.Aprovado => EstadoVistoria.Aprovada,
            EstadoRelatorioMissao.Enviado => EstadoVistoria.EmAnalise,
            _ when RegrasMissaoCampo.VisitaFeita(m) || m.EstadoRelatorio == EstadoRelatorioMissao.ComplementoPedido => EstadoVistoria.EmCurso,
            _ => m.EstadoVisita switch
            {
                EstadoVisita.Confirmada => EstadoVistoria.Marcada,
                EstadoVisita.Proposta or EstadoVisita.Reagendada => EstadoVistoria.DataProposta,
                _ => EstadoVistoria.PorMarcar
            }
        };
    }

    public async Task AvisarAceitacaoAsync(Proposta proposta, CancellationToken ct)
    {
        var c = await ContextoAsync(proposta.ParcelaId, ct);
        await avisos.AddAsync(new NotificacaoEquipa
        {
            Titulo = Cortar($"Proposta {proposta.Referencia} confirmada pelo agricultor", 150),
            Mensagem = Cortar($"{c?.Agricultor.Nome ?? "O agricultor"} aceitou as condições da proposta para {c?.Fazenda.Nome ?? "a fazenda"} · " +
                $"{c?.Parcela.Nome ?? "parcela"}. Envie um inspector para validar os dados presencialmente.", 1000),
            PropostaId = proposta.Id,
            CriadaEm = clock.AgoraUtc,
            CreatedAt = clock.AgoraUtc
        }, ct);
    }

    public async Task<VistoriaPropostaResponse?> ObterAsync(Proposta proposta, CancellationToken ct)
    {
        var m = await missoes.GetPorPropostaAsync(proposta.Id, ct);
        if (Estado(proposta, m) is not { } estado) return null;
        if (m is null || m.Estado == EstadoMissao.Cancelada)
            return new VistoriaPropostaResponse(estado, estado.GetDescription(), null, null, null, null, null, null, null, false);
        var inspector = actor.Perfil == PerfilActor.Agricultor ? null : (await utilizadores.GetByIdAsync(m.InspectorId, ct))?.NomeCompleto;
        var podeResponder = m.Estado is EstadoMissao.Atribuida or EstadoMissao.EmCurso && m.EstadoVisita == EstadoVisita.Proposta;
        return new VistoriaPropostaResponse(estado, estado.GetDescription(), m.Id, m.Referencia, inspector, m.DataLimite, m.DataProposta,
            m.EstadoVisita, m.CheckInEm, podeResponder);
    }

    public async Task AtribuirAsync(Guid propostaId, AtribuirVistoriaRequest request, CancellationToken ct)
    {
        Permissoes.ExigirFuncionario(actor, "atribuir vistorias");
        var proposta = await AceiteAsync(propostaId, ct);
        if (await missoes.GetPorPropostaAsync(proposta.Id, ct) is { } m && m.Estado != EstadoMissao.Cancelada)
            throw new ConflitoException(JaAtribuida, $"Esta proposta já tem a vistoria {m.Referencia}. Cancele-a para enviar outro inspector.");
        var instrucoes = string.IsNullOrWhiteSpace(request.Instrucoes)
            ? "Visitar a fazenda e confirmar presencialmente a localização, a área, a cultura e os dados declarados na proposta."
            : request.Instrucoes.Trim();
        var missao = await missaoService.CriarAsync(
            new CriarMissaoRequest(TipoMissao.VistoriaDeParcela, proposta.ParcelaId, null, request.InspectorId, request.DataLimite, instrucoes),
            ct, proposta.Id);
        await auditoria.RegistarAsync(AccoesAuditoria.AtribuirVistoriaProposta, EntidadesAuditoria.Proposta, proposta.Id,
            $"Vistoria {missao.Referencia} atribuída ao inspector {request.InspectorId} até {request.DataLimite:yyyy-MM-dd}.", ct);
        if (await ContextoAsync(proposta.ParcelaId, ct) is { } c)
            await notificacoes.NotificarAgricultorAsync(c.Agricultor.Id, null, TipoNotificacao.Visita, $"Vistoria da proposta {proposta.Referencia}",
                $"Um inspector da NOSSA vai visitar {c.Fazenda.Nome} para validar a sua proposta. Vai receber uma data para confirmar.", ct);
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task RecusarAsync(Guid propostaId, RecusarPropostaRequest request, CancellationToken ct)
    {
        Permissoes.ExigirFuncionario(actor, "recusar propostas");
        var motivo = request.Motivo?.Trim() ?? "";
        if (motivo.Length is < 5 or > 500)
            throw new ValidacaoException("MOTIVO_OBRIGATORIO", "motivo", "Indique o motivo (5 a 500 caracteres). O agricultor vai lê-lo.");
        var proposta = await AceiteAsync(propostaId, ct);
        proposta.Estado = EstadoProposta.Recusada;
        proposta.MotivoRecusa = motivo;
        if (await missoes.GetPorPropostaAsync(proposta.Id, ct) is { } m && m.Estado is EstadoMissao.Atribuida or EstadoMissao.EmCurso)
        {
            m.Estado = EstadoMissao.Cancelada;
            m.MotivoCancelamento = "A proposta foi recusada.";
            await auditoria.RegistarAsync("MissaoCancelada", nameof(Missao), m.Id, "Cancelada porque a proposta foi recusada.", ct);
            await avisosInspector.AvisarAsync(m, $"Missão {m.Referencia} cancelada", "A NOSSA recusou a proposta: já não é preciso visitar a fazenda.", ct);
        }
        await auditoria.RegistarAsync(AccoesAuditoria.RecusarProposta, EntidadesAuditoria.Proposta, proposta.Id,
            $"Estado: {EstadoProposta.Aceite} → {proposta.Estado}. {motivo}", ct);
        if (await ContextoAsync(proposta.ParcelaId, ct) is { } c)
            await notificacoes.NotificarAgricultorAsync(c.Agricultor.Id, null, TipoNotificacao.ApoliceRecusada, $"Proposta {proposta.Referencia} recusada",
                $"A NOSSA não pode avançar com esta proposta. Motivo: {motivo}", ct);
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task AposAprovacaoAsync(Missao missao, CancellationToken ct)
    {
        if (missao.PropostaId is not { } id || await propostas.GetByIdAsync(id, ct) is not { Estado: EstadoProposta.Aceite } proposta) return;
        // A espera pela visita não conta contra o agricultor: volta a ter o prazo completo para pagar.
        var dias = (int)(await LeitorParametros.ObterAsync(parametros, [CodigosParametros.CotacaoValidadeDias], clock.Hoje, ct))
            [CodigosParametros.CotacaoValidadeDias].Valor;
        var prazo = clock.Hoje.AddDays(dias);
        if (prazo > proposta.ExpiraEm) proposta.ExpiraEm = prazo;
        await auditoria.RegistarAsync(AccoesAuditoria.AprovarVistoriaProposta, EntidadesAuditoria.Proposta, proposta.Id,
            $"Vistoria {missao.Referencia}: dados validados; prémio a pagar até {proposta.ExpiraEm:yyyy-MM-dd}.", ct);
        if (await ContextoAsync(proposta.ParcelaId, ct) is { } c)
            await notificacoes.NotificarAgricultorAsync(c.Agricultor.Id, null, TipoNotificacao.Visita, $"Dados validados: {proposta.Referencia}",
                $"O inspector validou os dados da sua fazenda. Já pode pagar o prémio, até {proposta.ExpiraEm.ToData()}.", ct);
    }

    public async Task<IReadOnlyList<NotificacaoEquipaResponse>> NotificacoesAsync(bool soPorLer, CancellationToken ct) =>
        (await avisos.ListAsync(null, soPorLer, LimiteAvisos, ct)).Select(AvisosInspectorService.ToResponse).ToList();

    public async Task<NotificacaoEquipaResponse> MarcarLidaAsync(Guid id, CancellationToken ct)
    {
        var aviso = await avisos.GetByIdAsync(id, ct);
        if (aviso is null || aviso.InspectorId is not null) throw new NotFoundException("Notificação não encontrada.");
        if (!aviso.Lida)
        {
            aviso.Lida = true;
            aviso.LidaPor = Cortar(actor.Nome, 200);
            await unitOfWork.SaveChangesAsync(ct);
        }
        return AvisosInspectorService.ToResponse(aviso);
    }

    private async Task<Proposta> AceiteAsync(Guid id, CancellationToken ct)
    {
        var proposta = await propostas.GetByIdAsync(id, ct) ?? throw new NotFoundException("Proposta não encontrada.");
        if (proposta.Estado != EstadoProposta.Aceite)
            throw new ConflitoException(PropostaService.EstadoInvalido,
                $"A proposta está {proposta.Estado.GetDescription()}: só uma proposta aceite e ainda por pagar recebe esta acção.");
        return proposta;
    }

    private async Task<(Agricultor Agricultor, Fazenda Fazenda, Parcela Parcela)?> ContextoAsync(Guid parcelaId, CancellationToken ct) =>
        await parcelas.GetByIdAsync(parcelaId, ct) is { } p && await fazendas.GetByIdAsync(p.FazendaId, ct) is { } f
        && await agricultores.GetByIdAsync(f.AgricultorId, ct) is { } a ? (a, f, p) : null;

    private static string Cortar(string s, int max) => s.Length <= max ? s : s[..(max - 1)] + "…";
}
