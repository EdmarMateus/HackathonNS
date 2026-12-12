using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Regras;

/// <summary>Que decisões um funcionário pode tomar num caso, dado o estado do caso, o tipo e o que está à volta.</summary>
public static class RegrasCaso
{
    public static readonly IReadOnlySet<TipoDecisaoCaso> ExigemMotivo = new HashSet<TipoDecisaoCaso>
    {
        TipoDecisaoCaso.SuspenderPagamento, TipoDecisaoCaso.PedirInformacao, TipoDecisaoCaso.Encerrar
    };

    public static IReadOnlyList<TipoDecisaoCaso> DecisoesPossiveis(
        EstadoCaso estado, TipoCaso tipo, EstadoIndemnizacao? indemnizacao, EstadoApolice? apolice)
    {
        if (estado == EstadoCaso.Concluido)
            return [];

        var decisoes = new List<TipoDecisaoCaso>();
        var tratamentoPagamento = tipo is TipoCaso.IndemnizacaoAcimaDoLimite or TipoCaso.Reclamacao or TipoCaso.Outro;
        if (tratamentoPagamento && indemnizacao is { } i)
        {
            if (RegrasIndemnizacao.PodeAutorizar(i)) decisoes.Add(TipoDecisaoCaso.AutorizarPagamento);
            if (RegrasIndemnizacao.PodeSuspender(i)) decisoes.Add(TipoDecisaoCaso.SuspenderPagamento);
            if (RegrasIndemnizacao.PodeRetomar(i)) decisoes.Add(TipoDecisaoCaso.RetomarPagamento);
        }

        if (tipo != TipoCaso.IndemnizacaoAcimaDoLimite && apolice == EstadoApolice.Activa)
            decisoes.Add(TipoDecisaoCaso.ReprocessarAvaliacao);
        if (estado != EstadoCaso.AguardaInformacao)
            decisoes.Add(TipoDecisaoCaso.PedirInformacao);
        decisoes.Add(TipoDecisaoCaso.Encerrar);
        return decisoes;
    }

    /// <summary>Estado do caso depois de uma decisão.</summary>
    public static EstadoCaso EstadoDepois(TipoDecisaoCaso decisao, EstadoIndemnizacao? indemnizacaoDepois, EstadoApolice? apoliceDepois) =>
        decisao switch
        {
            TipoDecisaoCaso.AutorizarPagamento => EstadoCaso.Decidido,
            TipoDecisaoCaso.SuspenderPagamento => EstadoCaso.EmAnalise,
            TipoDecisaoCaso.RetomarPagamento => indemnizacaoDepois == EstadoIndemnizacao.Autorizada ? EstadoCaso.Decidido : EstadoCaso.EmAnalise,
            TipoDecisaoCaso.ReprocessarAvaliacao => apoliceDepois == EstadoApolice.Encerrada ? EstadoCaso.Decidido : EstadoCaso.EmAnalise,
            TipoDecisaoCaso.PedirInformacao => EstadoCaso.AguardaInformacao,
            TipoDecisaoCaso.Encerrar => EstadoCaso.Concluido,
            _ => EstadoCaso.EmAnalise
        };
}
