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
    IReadOnlyList<string> AvisosParametrosIlustrativos)
{
    // Fecho dos dados (D11 d): campos novos.
    public ExposicaoCarteiraResponse? Exposicao { get; init; }
    /// <summary>Alertas operacionais: fontes críticas, conflitos em quarentena, eventos suspensos, janelas fechadas sem evento.</summary>
    public IReadOnlyList<string> Alertas { get; init; } = [];
}

/// <param name="PerdaMaximaAoa">Se todas as apólices activas atingissem o nível mais severo (% do capital desse nível).</param>
/// <param name="IndemnizacoesPendentesAoa">Valor calculado dos eventos ainda por pagar (Confirmado, Aprovado, EmRevisao).</param>
public record ExposicaoCarteiraResponse(int ApolicesActivas, decimal CapitalExpostoAoa, decimal PremiosActivosAoa, decimal PerdaMaximaAoa,
    decimal IndemnizacoesPendentesAoa, int JanelasAbertas, int JanelasFechadasSemEvento);
