namespace CadeLabs.Application.DTOs.Response;

/// <summary>Pagamentos da apólice: o do prémio e, para quem vê a carteira, as indemnizações.</summary>
public record PagamentosApoliceResponse(PagamentoPremioResponse? Premio, IReadOnlyList<IndemnizacaoListaResponse>? Indemnizacoes);

/// <summary>
/// GET /ecras/apolice/{id} (fecho T7): tudo o que o ecrã da apólice precisa num pedido. Secção nula = o perfil não a pode ver
/// (ex.: o Cliente não recebe eventos nem indemnizações da carteira).
/// </summary>
public record EcraApoliceResponse(
    ApoliceResponse Apolice,
    PropostaResponse? Proposta,
    ParcelaResponse Parcela,
    FazendaResponse Fazenda,
    PagamentosApoliceResponse Pagamentos,
    IReadOnlyList<EventoSinistroResponse>? Eventos,
    DecisaoResponse? ResumoExplicacao,
    IReadOnlyList<string> Avisos,
    IReadOnlyList<AccaoDisponivelResponse> ProximasAccoes);

/// <summary>GET /ecras/painel-gestor (fecho T7): o painel do Gestor e do Operador num pedido.</summary>
public record EcraPainelGestorResponse(
    PainelResumoResponse Resumo,
    IndicadoresResponse Indicadores,
    CoberturaResumoResponse Cobertura,
    MonitorizacaoResponse Monitorizacao,
    IReadOnlyList<EventoSinistroResponse> EventosEmRevisao,
    ParametrosPendentesResumoResponse ParametrosPendentes,
    IReadOnlyList<MissaoResponse> MissoesAbertas,
    IReadOnlyList<string> AvisosParametrosIlustrativos);
