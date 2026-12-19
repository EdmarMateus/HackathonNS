using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Seguranca;

/// <summary>
/// proximasAccoes (T7): o que o utilizador actual pode fazer agora sobre um recurso, por estado, perfil e propriedade.
/// Os perfis vêm da matriz única de políticas (IMatrizPermissoes ← Politicas.cs): mudar a matriz muda os botões.
/// Só sugere: o servidor volta a verificar tudo quando o pedido chega.
/// </summary>
public interface IAccoesDisponiveis
{
    IReadOnlyList<AccaoDisponivelResponse> DaMissao(Missao m);
    IReadOnlyList<AccaoDisponivelResponse> DaProposta(Proposta p, bool pagamentoConfirmado, EstadoVistoria? vistoria = null);
    IReadOnlyList<AccaoDisponivelResponse> DaApolice(Guid apoliceId, EstadoApolice estado);
    IReadOnlyList<AccaoDisponivelResponse> DoEventoSinistro(Guid eventoId, EstadoEventoSinistro estado, bool ordemEmitida);
    IReadOnlyList<AccaoDisponivelResponse> DoCaso(Guid casoId, EstadoCaso estado);
}

public class AccoesDisponiveis(IActorContext actor, IMatrizPermissoes matriz) : IAccoesDisponiveis
{
    /// <summary>Nomes das políticas de Politicas.cs (a API valida-os num teste).</summary>
    public static class P
    {
        public const string PodeDecidir = "PodeDecidir";
        public const string PodeVerCarteira = "PodeVerCarteira";
        public const string PodeVerDadosProprios = "PodeVerDadosProprios";
        public const string PodeEmitirApolice = "PodeEmitirApolice";
        public const string PodeGerirMissoes = "PodeGerirMissoes";
        public const string PodeExecutarMissoes = "PodeExecutarMissoes";
        public static readonly string[] Todas =
            [PodeDecidir, PodeVerCarteira, PodeVerDadosProprios, PodeEmitirApolice, PodeGerirMissoes, PodeExecutarMissoes];
    }

    private const string Base = "/api/v1";

    private bool Pode(string politica) =>
        PerfisAcesso.DeActor(actor.Perfil) is { } perfil && matriz.Para(perfil).Contains(politica);

    private static AccaoDisponivelResponse A(string accao, string rotulo, string metodo, string href) => new(accao, rotulo, metodo, href);

    public IReadOnlyList<AccaoDisponivelResponse> DaMissao(Missao m)
    {
        var r = new List<AccaoDisponivelResponse>();
        var dono = actor.Perfil == PerfilActor.Inspector && Guid.TryParse(actor.Sub, out var sub) && sub == m.InspectorId;
        var href = $"{Base}/missoes/{m.Id}";
        if (m.Estado == EstadoMissao.Atribuida && dono && Pode(P.PodeExecutarMissoes))
            r.Add(A("iniciar", "Iniciar missão", "POST", $"{href}/iniciar"));
        if (m.Estado == EstadoMissao.EmCurso && dono && Pode(P.PodeExecutarMissoes))
            r.Add(A("relatorio", "Enviar relatório", "POST", $"{href}/relatorio"));
        if (m.Estado is EstadoMissao.Atribuida or EstadoMissao.EmCurso && Pode(P.PodeGerirMissoes))
            r.Add(A("cancelar", "Cancelar missão", "POST", $"{href}/cancelar"));
        return r;
    }

    public IReadOnlyList<AccaoDisponivelResponse> DaProposta(Proposta p, bool pagamentoConfirmado, EstadoVistoria? vistoria = null)
    {
        var r = new List<AccaoDisponivelResponse>();
        var href = $"{Base}/propostas/{p.Id}";
        switch (p.Estado)
        {
            case EstadoProposta.Cotada when Pode(P.PodeVerDadosProprios):
                r.Add(A("aceitar", "Aceitar condições", "POST", $"{href}/aceitar"));
                break;
            case EstadoProposta.Aceite:
                if (vistoria is null or EstadoVistoria.Aprovada && Pode(P.PodeVerDadosProprios))
                    r.Add(A("pagamento", "Pagar o prémio", "POST", $"{href}/pagamento"));
                if (vistoria == EstadoVistoria.PorAtribuir && Pode(P.PodeGerirMissoes))
                    r.Add(A("atribuirVistoria", "Enviar inspector", "POST", $"{href}/vistoria"));
                if (vistoria is not null && Pode(P.PodeGerirMissoes))
                    r.Add(A("recusar", "Recusar proposta", "POST", $"{href}/recusar"));
                break;
            case EstadoProposta.ProntaAEmitir when pagamentoConfirmado && Pode(P.PodeEmitirApolice):
                r.Add(A("emitir", "Emitir apólice", "POST", $"{href}/emitir"));
                break;
        }
        return r;
    }

    public IReadOnlyList<AccaoDisponivelResponse> DaApolice(Guid apoliceId, EstadoApolice estado)
    {
        var r = new List<AccaoDisponivelResponse>();
        if (Pode(P.PodeVerDadosProprios))
            r.Add(A("explicacao", "Ver explicação", "GET", $"{Base}/apolices/{apoliceId}/explicacao"));
        if (estado == EstadoApolice.Activa && Pode(P.PodeGerirMissoes))
            r.Add(A("criarMissao", "Pedir vistoria", "POST", $"{Base}/missoes"));
        return r;
    }

    public IReadOnlyList<AccaoDisponivelResponse> DoEventoSinistro(Guid eventoId, EstadoEventoSinistro estado, bool ordemEmitida)
    {
        var r = new List<AccaoDisponivelResponse>();
        var href = $"{Base}/eventos/{eventoId}";
        if (!Pode(P.PodeDecidir)) return r;
        if (estado is EstadoEventoSinistro.EmRevisao or EstadoEventoSinistro.Confirmado)
            r.Add(A("decidir", "Aprovar ou rejeitar", "POST", $"{href}/decisao"));
        if (estado == EstadoEventoSinistro.Aprovado && !ordemEmitida)
            r.Add(A("pagamentoSimulado", "Emitir ordem de pagamento (simulação)", "POST", $"{href}/pagamento-simulado"));
        if (estado == EstadoEventoSinistro.Aprovado && ordemEmitida)
            r.Add(A("confirmarPagamento", "Confirmar pagamento (simulação)", "POST", $"{href}/pagamento-simulado/confirmar"));
        return r;
    }

    public IReadOnlyList<AccaoDisponivelResponse> DoCaso(Guid casoId, EstadoCaso estado)
    {
        var r = new List<AccaoDisponivelResponse>();
        var href = $"{Base}/casos/{casoId}";
        if (estado == EstadoCaso.Concluido) return r;
        if (Pode(P.PodeVerDadosProprios))
            r.Add(A("mensagem", "Enviar mensagem", "POST", $"{href}/mensagens"));
        if (estado != EstadoCaso.Decidido && Pode(P.PodeDecidir))
            r.Add(A("decidir", "Decidir processo", "POST", $"{href}/decisao"));
        return r;
    }
}
