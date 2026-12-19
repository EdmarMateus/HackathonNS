import { http, orFallback } from './http'
import type {
  AcompanhamentoResponse,
  ApoliceResponse,
  AvaliacaoMultiFonteApoliceResponse,
  CatalogosProvinciasResponse,
  CenarioDemo,
  ChuvaRecebidaRequest,
  ClimaApoliceResponse,
  CotacaoResponse,
  CreateApoliceRequest,
  CreateCotacaoRequest,
  CreateFazendaRequest,
  CreateParcelaRequest,
  CulturaCatalogoApi,
  DemoAvancarResponse,
  DemoCenarioResponse,
  DemoRemocaoResponse,
  EstacaoResponse,
  EventoResponse,
  ExplicacaoResponse,
  FazendaResponse,
  Guid,
  IndemnizacaoResponse,
  IngestaoResponse,
  NotificacaoResponse,
  PagamentoAgricultorResponse,
  PainelResumoResponse,
  ParcelaResponse,
  ProdutoResponse,
  SimularGatilhoMultiFonteRequest,
  VarianteRecusa,
  ZonaParcelaResponse,
} from './types'

const V1 = '/api/v1'
type Opts = { signal?: AbortSignal }

// ---------- Disponível no dev ----------

export const cotacoesApi = {
  /** Simula a cotação de uma parcela. Não grava nada. */
  criar: (body: CreateCotacaoRequest, opts?: Opts) => http.post<CotacaoResponse>(`${V1}/cotacoes`, body, opts),
}

export const estacoesApi = {
  listar: (opts?: Opts) => http.get<EstacaoResponse[]>(`${V1}/estacoes`, opts),
}

export const produtosApi = {
  listar: (opts?: Opts) => http.get<ProdutoResponse[]>(`${V1}/produtos`, opts),
}

export const catalogosApi = {
  provincias: (opts?: Opts) => http.get<CatalogosProvinciasResponse>(`${V1}/catalogos/provincias`, opts),
  culturas: (opts?: Opts) => http.get<CulturaCatalogoApi[]>(`${V1}/catalogos/culturas`, opts),
}

export const fazendasApi = {
  listar: (opts?: Opts) => http.get<FazendaResponse[]>(`${V1}/fazendas`, opts),
  criar: (body: CreateFazendaRequest, opts?: Opts) => http.post<FazendaResponse>(`${V1}/fazendas`, body, opts),
}

export const parcelasApi = {
  listar: (fazendaId?: Guid, opts?: Opts) => http.get<ParcelaResponse[]>(`${V1}/parcelas`, { ...opts, query: { fazendaId } }),
  criar: (body: CreateParcelaRequest, opts?: Opts) => http.post<ParcelaResponse>(`${V1}/parcelas`, body, opts),
  zona: (id: Guid, opts?: Opts) => orFallback<ZonaParcelaResponse | null>(http.get<ZonaParcelaResponse>(`${V1}/parcelas/${id}/zona`, opts), null),
}

export const apolicesApi = {
  /** Pedido de adesão. Se não for elegível, a apólice volta com estado `Recusada` e o motivo. */
  criar: (body: CreateApoliceRequest, opts?: Opts) => http.post<ApoliceResponse>(`${V1}/apolices`, body, opts),
  listar: (agricultorId?: Guid, opts?: Opts) => http.get<ApoliceResponse[]>(`${V1}/apolices`, { ...opts, query: { agricultorId } }),
  obter: (id: Guid, opts?: Opts) => http.get<ApoliceResponse>(`${V1}/apolices/${id}`, opts),
  pagarSimulado: (id: Guid, opts?: Opts) => http.post<ApoliceResponse>(`${V1}/apolices/${id}/pagamento-simulado`, undefined, opts),
  /** P2: devolve `null` enquanto o endpoint não estiver publicado. */
  acompanhamento: (id: Guid, opts?: Opts) =>
    orFallback<AcompanhamentoResponse | null>(http.get<AcompanhamentoResponse>(`${V1}/apolices/${id}/acompanhamento`, opts), null),
  /** P2 (contrato provisório): devolve `null` enquanto o endpoint não estiver publicado. */
  explicacao: (id: Guid, opts?: Opts) =>
    orFallback<ExplicacaoResponse | null>(http.get<ExplicacaoResponse>(`${V1}/apolices/${id}/explicacao`, opts), null),
  clima: (id: Guid, dias = 30, opts?: Opts) =>
    orFallback<ClimaApoliceResponse | null>(http.get<ClimaApoliceResponse>(`${V1}/apolices/${id}/clima`, { ...opts, query: { dias } }), null),
  pagamentos: (id: Guid, opts?: Opts) =>
    orFallback<{ itens: PagamentoAgricultorResponse[]; total?: number }>(http.get<{ itens: PagamentoAgricultorResponse[]; total?: number }>(`${V1}/apolices/${id}/pagamentos`, opts), { itens: [] }),
  avaliacaoFontes: (id: Guid, opts?: Opts) =>
    orFallback<AvaliacaoMultiFonteApoliceResponse | null>(http.get<AvaliacaoMultiFonteApoliceResponse>(`${V1}/apolices/${id}/avaliacao-fontes`, opts), null),
  simularAvaliacaoFontes: (id: Guid, body: SimularGatilhoMultiFonteRequest, opts?: Opts) =>
    http.post<AvaliacaoMultiFonteApoliceResponse>(`${V1}/apolices/${id}/avaliacao-fontes/simular`, body, opts),
  pagarIndemnizacao: (id: Guid, opts?: Opts) =>
    http.post<IndemnizacaoResponse>(`${V1}/apolices/${id}/indemnizacao/pagamento-simulado`, undefined, opts),
}

// ---------- P2: ainda por chegar ao dev. Devolvem dados vazios até lá. ----------

export const eventosApi = {
  listar: (limite = 50, opts?: Opts) => orFallback(http.get<EventoResponse[]>(`${V1}/eventos`, { ...opts, query: { limite } }), []),
  /** Escrita: sem fallback, porque o ecrã tem de saber que não ficou registado. */
  receberChuva: (body: ChuvaRecebidaRequest, opts?: Opts) => http.post<IngestaoResponse>(`${V1}/eventos/chuva`, body, opts),
}

export const notificacoesApi = {
  listar: (agricultorId: Guid, opts?: Opts) =>
    orFallback(http.get<NotificacaoResponse[]>(`${V1}/notificacoes`, { ...opts, query: { agricultorId } }), []),
  marcarLida: (id: Guid, opts?: Opts) => http.post<NotificacaoResponse>(`${V1}/notificacoes/${id}/lida`, undefined, opts),
}

export const painelApi = {
  /** Contrato provisório. Devolve zeros enquanto o endpoint não estiver publicado. */
  resumo: (opts?: Opts) =>
    orFallback<PainelResumoResponse>(http.get<PainelResumoResponse>(`${V1}/painel/resumo`, opts), {
      apolicesActivas: 0,
      capitalSegurado: 0,
      premiosEmitidos: 0,
      indemnizacoesCalculadas: 0,
    }),
}

export const demoApi = {
  criarCenario: (cenario: CenarioDemo, variante?: VarianteRecusa, opts?: Opts) =>
    http.post<DemoCenarioResponse>(`${V1}/demo/cenarios/${cenario}`, undefined, { ...opts, query: { variante } }),
  /** Envia a chuva dos próximos `dias` (omissão 1) ou de todos até `ateDia`. Idempotente. */
  avancar: (apoliceId: Guid, params: { dias?: number; ateDia?: number } = {}, opts?: Opts) =>
    http.post<DemoAvancarResponse>(`${V1}/demo/apolices/${apoliceId}/avancar`, undefined, { ...opts, query: params }),
  remover: (opts?: Opts) => http.delete<DemoRemocaoResponse>(`${V1}/demo`, opts),
}
