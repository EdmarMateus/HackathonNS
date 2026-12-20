/**
 * Chamadas à API por área, tipadas com docs/openapi.json (openapi-tipos.ts) e com caminhos verificados (rota()).
 * Regras: listas paginadas por obterPagina(); escritas de campo e de pagamento com Idempotency-Key (o chamador guarda a chave
 * e reutiliza-a nos reenvios).
 */
import { http, type Opcoes } from './http'
import { rota } from './caminhos'
import { obterPagina, TAMANHO_MAXIMO, type Pagina } from './paginacao'
import type * as T from './openapi-tipos'
import type { LimitesPiloto } from '../dominio/geometria'

type O = Pick<Opcoes, 'signal'>
type Filtros = Record<string, string | number | boolean | null | undefined>
const pagina = <I>(c: string, p: number, tamanho: number, filtros: Filtros = {}, o: O = {}) =>
  obterPagina<I>(c, { pagina: p, tamanho, filtros }, o)
/** Todas as páginas de uma lista, para pesquisar no ecrã o que a API não sabe filtrar. */
async function todas<I>(ler: (p: number, tamanho: number) => Promise<Pagina<I>>) {
  const itens: I[] = []
  for (let p = 1; ; p++) {
    const r = await ler(p, TAMANHO_MAXIMO)
    itens.push(...r.itens)
    if (r.itens.length === 0 || itens.length >= r.total) return itens
  }
}

export type { Pagina }

// ---------- Autenticação ----------
export const auth = {
  entrar: (b: T.EntrarRequest) => http.post<T.SessaoResponse>(rota('/api/v1/auth/entrar'), b, { semAuth: true, semRepeticao: true }),
  registar: (b: T.RegistarClienteRequest) => http.post<T.UtilizadorResponse>(rota('/api/v1/auth/registar'), b, { semAuth: true, semRepeticao: true }),
  sair: (refreshToken: string | null) => http.post<void>(rota('/api/v1/auth/sair'), { refreshToken } satisfies T.SairRequest, { semAuth: true, semRepeticao: true }),
  eu: (o: O = {}) => http.get<T.EuResponse>(rota('/api/v1/auth/eu'), o),
  alterarPalavraPasse: (b: T.AlterarPalavraPasseRequest) => http.post<void>(rota('/api/v1/auth/alterar-palavra-passe'), b, { semRepeticao: true }),
}

// ---------- Catálogos ----------
export const catalogos = {
  todos: (o: O = {}) => http.get<T.CatalogosResponse>(rota('/api/v1/catalogos'), { ...o, semAuth: true }),
  provincias: (o: O = {}) => http.get<T.OpcaoResponse[]>(rota('/api/v1/provincias'), { ...o, semAuth: true }),
  provinciasDetalhadas: (o: O = {}) => http.get<{ provincias?: { codigo?: T.Provincia; nome?: string; municipios?: string[]; suportada?: boolean }[] }>(rota('/api/v1/catalogos/provincias'), { ...o, semAuth: true }),
  culturasPorProvincia: (o: O = {}) => http.get<T.CulturasProvinciaResponse[]>(rota('/api/v1/catalogos/culturas-por-provincia'), { ...o, semAuth: true }),
  limitesPiloto: (o: O = {}) => http.get<LimitesPiloto>(rota('/api/v1/catalogos/limites-piloto'), { ...o, semAuth: true }),
  culturas: (o: O = {}) => http.get<T.OpcaoResponse[]>(rota('/api/v1/culturas'), { ...o, semAuth: true }),
}

// ---------- Agricultor ----------
export const agricultor = {
  inicio: (agricultorId?: string, o: O = {}) => http.get<T.InicioAgricultorResponse>(rota('/api/v1/ecras/inicio-agricultor'), { ...o, query: { agricultorId } }),
  fazendas: (o: O = {}) => http.get<T.FazendaResponse[]>(rota('/api/v1/fazendas'), o),
  criarFazenda: (b: T.CreateFazendaRequest) => http.post<T.FazendaResponse>(rota('/api/v1/fazendas'), b, { semRepeticao: true }),
  alterarFazenda: (id: string, b: T.UpdateFazendaRequest) => http.put<T.FazendaResponse>(rota('/api/v1/fazendas/{id}', { id }), b, { semRepeticao: true }),
  parcelas: (fazendaId?: string, o: O = {}) => http.get<T.ParcelaResponse[]>(rota('/api/v1/parcelas'), { ...o, query: { fazendaId } }),
  parcela: (id: string, o: O = {}) => http.get<T.ParcelaResponse>(rota('/api/v1/parcelas/{id}', { id }), o),
  chuvaMensal: (id: string, cultura?: T.Cultura, o: O = {}) => http.get<T.ClimaMensalResponse>(rota('/api/v1/parcelas/{id}/chuva-mensal', { id }), { ...o, query: { cultura } }),
  alterarParcela: (id: string, b: T.UpdateParcelaRequest) => http.put<T.ParcelaResponse>(rota('/api/v1/parcelas/{id}', { id }), b, { semRepeticao: true }),
  criarParcela: (b: T.CreateParcelaRequest) => http.post<T.ParcelaResponse>(rota('/api/v1/parcelas'), b, { semRepeticao: true }),
  indice: (id: string, o: O = {}) => http.get<T.IndiceApoliceResponse>(rota('/api/v1/apolices/{id}/indice', { id }), o),
  conta: (agricultorId: string, o: O = {}) => http.get<T.ContaPagamentoResponse>(rota('/api/v1/agricultores/{id}/conta-pagamento', { id: agricultorId }), o),
  definirConta: (agricultorId: string, b: T.DefinirContaPagamentoRequest) => http.put<T.ContaPagamentoResponse>(rota('/api/v1/agricultores/{id}/conta-pagamento', { id: agricultorId }), b, { semRepeticao: true }),
  endossos: (id: string, o: O = {}) => http.get<T.EndossoResponse[]>(rota('/api/v1/apolices/{id}/endossos', { id }), o),
  zonaParcela: (id: string, o: O = {}) => http.get<T.ZonaParcelaResponse>(rota('/api/v1/parcelas/{id}/zona', { id }), o),
  produtos: (o: O = {}) => http.get<T.ProdutoResponse[]>(rota('/api/v1/produtos'), o),
  cotar: (b: T.CreateCotacaoRequest, o: O = {}) => http.post<T.CotacaoResponse>(rota('/api/v1/cotacoes'), b, { ...o, semRepeticao: true }),
  criarProposta: (b: T.CreatePropostaRequest) => http.post<T.PropostaResponse>(rota('/api/v1/propostas'), b, { semRepeticao: true }),
  propostas: (p = 1, tamanho = 20, o: O = {}) => pagina<T.PropostaListaItemResponse>(rota('/api/v1/propostas'), p, tamanho, {}, o),
  proposta: (id: string, o: O = {}) => http.get<T.PropostaResponse>(rota('/api/v1/propostas/{id}', { id }), o),
  aceitarProposta: (id: string) => http.post<T.PropostaResponse>(rota('/api/v1/propostas/{id}/aceitar', { id }), { aceitoCondicoes: true } satisfies T.AceitarPropostaRequest, { semRepeticao: true }),
  emitirProposta: (id: string) => http.post<T.ApoliceResponse>(rota('/api/v1/propostas/{id}/emitir', { id }), undefined, { semRepeticao: true }),
  pagamentoProposta: (id: string, o: O = {}) => http.get<T.PagamentoPropostaResponse>(rota('/api/v1/propostas/{id}/pagamento', { id }), o),
  iniciarPagamento: (id: string) => http.post<T.PagamentoPremioResponse>(rota('/api/v1/propostas/{id}/pagamento', { id }), undefined, { semRepeticao: true }),
  simularPagamento: (id: string, b: T.SimularPagamentoRequest, chave: string) =>
    http.post<T.PagamentoPropostaResponse>(rota('/api/v1/propostas/{id}/pagamento/simular', { id }), b, { idempotencia: chave }),
  apolices: (p = 1, tamanho = 20, o: O = {}) => pagina<T.ApoliceListaItemResponse>(rota('/api/v1/apolices'), p, tamanho, {}, o),
  ecraApolice: (id: string, o: O = {}) => http.get<T.EcraApoliceResponse>(rota('/api/v1/ecras/apolice/{id}', { id }), o),
  clima: (id: string, dias = 30, o: O = {}) => http.get<T.ClimaApoliceResponse>(rota('/api/v1/apolices/{id}/clima', { id }), { ...o, query: { dias } }),
  explicacao: (id: string, o: O = {}) => http.get<T.ExplicacaoResponse>(rota('/api/v1/apolices/{id}/explicacao', { id }), o),
  eventosApolice: (id: string, p = 1, tamanho = 20, o: O = {}) => pagina<T.EventoAgricultorResponse>(rota('/api/v1/apolices/{id}/eventos', { id }), p, tamanho, {}, o),
  pagamentosApolice: (id: string, p = 1, tamanho = 20, o: O = {}) => pagina<T.PagamentoAgricultorResponse>(rota('/api/v1/apolices/{id}/pagamentos', { id }), p, tamanho, {}, o),
  visitas: (p = 1, tamanho = 20, o: O = {}) => pagina<T.VisitaAgricultorResponse>(rota('/api/v1/visitas'), p, tamanho, {}, o),
  responderVisita: (missaoId: string, b: T.ResponderVisitaRequest, chave: string) =>
    http.post<T.MissaoResponse>(rota('/api/v1/missoes/{id}/visita/responder', { id: missaoId }), b, { idempotencia: chave }),
  notificacoes: (o: O = {}) => http.get<T.NotificacaoResponse[]>(rota('/api/v1/notificacoes'), o),
  marcarLida: (id: string) => http.post<T.NotificacaoResponse>(rota('/api/v1/notificacoes/{id}/lida', { id }), undefined, { semRepeticao: true }),
}

// ---------- Casos (agricultor e staff) ----------
export const casos = {
  listar: (f: { estado?: string; tipo?: string; prioridade?: string; agricultorId?: string } = {}, o: O = {}) =>
    http.get<T.CasoResumoResponse[]>(rota('/api/v1/casos'), { ...o, query: f }),
  obter: (id: string, o: O = {}) => http.get<T.CasoDetalheResponse>(rota('/api/v1/casos/{id}', { id }), o),
  criar: (b: T.CreateCasoRequest) => http.post<T.CasoDetalheResponse>(rota('/api/v1/casos'), b, { semRepeticao: true }),
  actualizar: (id: string, b: T.UpdateCasoRequest, chave: string) => http.put<T.CasoDetalheResponse>(rota('/api/v1/casos/{id}', { id }), b, { idempotencia: chave }),
  submeter: (id: string, chave: string) => http.post<T.CasoDetalheResponse>(rota('/api/v1/casos/{id}/submeter', { id }), undefined, { idempotencia: chave }),
  mensagem: (id: string, b: T.MensagemCasoRequest) => http.post<T.CasoDetalheResponse>(rota('/api/v1/casos/{id}/mensagens', { id }), b, { semRepeticao: true }),
  triagem: (id: string, b: T.TriagemCasoRequest) => http.post<T.CasoDetalheResponse>(rota('/api/v1/casos/{id}/triagem', { id }), b, { semRepeticao: true }),
  decidir: (id: string, b: T.DecisaoCasoRequest) => http.post<T.CasoDetalheResponse>(rota('/api/v1/casos/{id}/decisao', { id }), b, { semRepeticao: true }),
  atribuirMissao: (id: string, b: T.AtribuirMissaoCasoRequest) => http.post<T.MissaoResponse>(rota('/api/v1/casos/{id}/atribuir-missao', { id }), b, { semRepeticao: true }),
  anexos: (id: string, o: O = {}) => http.get<T.AnexoResponse[]>(rota('/api/v1/casos/{id}/anexos', { id }), o),
  anexar: (id: string, f: FormData, chave: string) => http.post<T.AnexoResponse>(rota('/api/v1/casos/{id}/anexos', { id }), f, { idempotencia: chave }),
}

// ---------- Funcionário (Gestor e Operador) ----------
export type FiltroPainel = { campanha?: string; provincia?: string; cultura?: string }
export const staff = {
  resumo: (f: FiltroPainel = {}, o: O = {}) => http.get<T.PainelResumoResponse>(rota('/api/v1/painel/resumo'), { ...o, query: f }),
  evolucao: (meses = 12, f: FiltroPainel = {}, o: O = {}) => http.get<T.EvolucaoPainelResponse>(rota('/api/v1/painel/evolucao'), { ...o, query: { ...f, meses } }),
  distribuicao: (f: FiltroPainel = {}, o: O = {}) => http.get<T.DistribuicaoPainelResponse>(rota('/api/v1/painel/distribuicao'), { ...o, query: f }),
  indicadores: (o: O = {}) => http.get<T.IndicadoresResponse>(rota('/api/v1/painel/indicadores'), o),
  fila: (p = 1, tamanho = 20, f: Filtros = {}, o: O = {}) => pagina<T.ItemFilaResponse>(rota('/api/v1/fila-trabalho'), p, tamanho, f, o),
  contagemFila: (o: O = {}) => http.get<T.ContagemFilaResponse>(rota('/api/v1/fila-trabalho/contagem'), o),
  referencia: (r: string, o: O = {}) => http.get<T.ReferenciaResolvidaResponse>(rota('/api/v1/referencias/{referencia}', { referencia: r }), o),
  agricultores: (p = 1, tamanho = 20, f: Filtros = {}, o: O = {}) => pagina<T.AgricultorListaItemResponse>(rota('/api/v1/agricultores'), p, tamanho, f, o),
  agricultor: (id: string, o: O = {}) => http.get<T.AgricultorResponse>(rota('/api/v1/agricultores/{id}', { id }), o),
  criarAgricultor: (b: T.CreateAgricultorRequest) => http.post<T.AgricultorResponse>(rota('/api/v1/agricultores'), b, { semRepeticao: true }),
  fazendas: (agricultorId: string, o: O = {}) => http.get<T.FazendaResponse[]>(rota('/api/v1/fazendas'), { ...o, query: { agricultorId } }),
  parcelas: (fazendaId: string, o: O = {}) => http.get<T.ParcelaResponse[]>(rota('/api/v1/parcelas'), { ...o, query: { fazendaId } }),
  inspectores: (o: O = {}) => http.get<T.InspectorOpcaoResponse[]>(rota('/api/v1/missoes/inspectores'), o),
  propostas: (p = 1, tamanho = 20, f: Filtros = {}, o: O = {}) => pagina<T.PropostaListaItemResponse>(rota('/api/v1/propostas'), p, tamanho, f, o),
  proposta: (id: string, o: O = {}) => http.get<T.PropostaResponse>(rota('/api/v1/propostas/{id}', { id }), o),
  atribuirVistoria: (id: string, b: T.AtribuirVistoriaRequest) => http.post<T.PropostaResponse>(rota('/api/v1/propostas/{id}/vistoria', { id }), b, { semRepeticao: true }),
  recusarProposta: (id: string, motivo: string) => http.post<T.PropostaResponse>(rota('/api/v1/propostas/{id}/recusar', { id }), { motivo } satisfies T.RecusarPropostaRequest, { semRepeticao: true }),
  notificacoesEquipa: (o: O = {}) => http.get<T.NotificacaoEquipaResponse[]>(rota('/api/v1/notificacoes-equipa'), o),
  marcarAvisoLido: (id: string) => http.post<T.NotificacaoEquipaResponse>(rota('/api/v1/notificacoes-equipa/{id}/lida', { id }), undefined, { semRepeticao: true }),
  apolices: (p = 1, tamanho = 20, f: Filtros = {}, o: O = {}) => pagina<T.ApoliceListaItemResponse>(rota('/api/v1/apolices'), p, tamanho, f, o),
  emitir: (propostaId: string) => http.post<T.ApoliceResponse>(rota('/api/v1/propostas/{id}/emitir', { id: propostaId }), undefined, { semRepeticao: true }),
  cobrancas: (p = 1, tamanho = 20, f: Filtros = {}, o: O = {}) => pagina<T.CobrancaItemResponse>(rota('/api/v1/cobrancas'), p, tamanho, f, o),
  confirmarPremioSimulado: (pagamentoPremioId: string, chave: string) =>
    http.post<T.PagamentoPremioResponse>(rota('/api/v1/pagamentos-premio/{id}/simular-confirmacao', { id: pagamentoPremioId }), undefined, { idempotencia: chave }),
  pagamentos: (p = 1, tamanho = 20, f: Filtros = {}, o: O = {}) => pagina<T.PagamentoListaItemResponse>(rota('/api/v1/pagamentos'), p, tamanho, f, o),
  pagamento: (id: string, o: O = {}) => http.get<T.PagamentoDetalheResponse>(rota('/api/v1/pagamentos/{id}', { id }), o),
  autorizarPagamento: (id: string, chave: string) => http.post<T.PagamentoDetalheResponse>(rota('/api/v1/pagamentos/{id}/autorizar', { id }), undefined, { idempotencia: chave }),
  rejeitarPagamento: (id: string, motivo: string, chave: string) =>
    http.post<T.PagamentoDetalheResponse>(rota('/api/v1/pagamentos/{id}/rejeitar', { id }), { motivo } satisfies T.RejeitarPagamentoRequest, { idempotencia: chave }),
  eventos: (p = 1, tamanho = 20, f: Filtros = {}, o: O = {}) => pagina<T.EventoListaItemResponse>(rota('/api/v1/eventos/sinistros'), p, tamanho, f, o),
  evento: (id: string, o: O = {}) => http.get<T.EventoSinistroResponse>(rota('/api/v1/eventos/{id}', { id }), o),
  evidenciaEvento: (id: string, o: O = {}) => http.get<T.EvidenciaEventoResponse>(rota('/api/v1/eventos/{id}/evidencia', { id }), o),
  reproduzirEvento: (id: string, o: O = {}) => http.get<T.RecalculoEventoResponse>(rota('/api/v1/eventos/{id}/reproduzir', { id }), o),
  duplicados: (o: O = {}) => http.get<T.PedidoDuplicadoResponse[]>(rota('/api/v1/eventos/duplicados'), { ...o, query: { limit: 500 } }),
  riscoBase: (o: O = {}) => http.get<T.RiscoBaseResponse[]>(rota('/api/v1/eventos/risco-base'), { ...o, query: { limit: 500 } }),
  gerarEvento: (b: T.GerarEventoRequest) => http.post<T.EventoSinistroResponse>(rota('/api/v1/eventos/gerar'), b, { semRepeticao: true }),
  /** Só as apólices activas e encerradas geram eventos. */
  apolicesComEventos: async (o: O = {}) => (await Promise.all((['Activa', 'Encerrada'] satisfies T.EstadoApolice[]).map((estado) =>
    todas((p, t) => pagina<T.ApoliceListaItemResponse>(rota('/api/v1/apolices'), p, t, { estado }, o))))).flat(),
  decidirEvento: (id: string, b: T.DecisaoEventoRequest) => http.post<T.EventoSinistroResponse>(rota('/api/v1/eventos/{id}/decisao', { id }), b, { semRepeticao: true }),
  missoes: (f: Filtros = {}, o: O = {}) => http.get<T.MissaoResponse[]>(rota('/api/v1/missoes'), { ...o, query: f }),
  criarMissao: (b: T.CriarMissaoRequest) => http.post<T.MissaoResponse>(rota('/api/v1/missoes'), b, { semRepeticao: true }),
  cancelarMissao: (id: string, motivo: string) => http.post<T.MissaoResponse>(rota('/api/v1/missoes/{id}/cancelar', { id }), { motivo } satisfies T.CancelarMissaoRequest, { semRepeticao: true }),
  relatorioMissao: (id: string, o: O = {}) => http.get<T.RelatorioMissaoV2Response>(rota('/api/v1/missoes/{id}/relatorio', { id }), o),
  evidenciasMissao: (id: string, o: O = {}) => http.get<T.AnexoResponse[]>(rota('/api/v1/missoes/{id}/evidencias', { id }), o),
  conteudoEvidencia: (id: string, anexoId: string, o: O = {}) => http.get<Blob>(rota('/api/v1/missoes/{id}/evidencias/{anexoId}/conteudo', { id, anexoId }), { ...o, resposta: 'blob' }),
  revisaoRelatorio: (id: string, b: T.RevisaoRelatorioRequest) => http.post<T.RelatorioMissaoV2Response>(rota('/api/v1/missoes/{id}/relatorio/revisao', { id }), b, { semRepeticao: true }),
  auditoria: (limit = 100, o: O = {}) => http.get<T.RegistoAuditoriaResponse[]>(rota('/api/v1/auditoria'), { ...o, query: { limit } }),
  auditoriaSeguranca: (limit = 100, o: O = {}) => http.get<T.EventoSegurancaResponse[]>(rota('/api/v1/auditoria/seguranca'), { ...o, query: { limit } }),
  utilizadores: (p = 1, tamanho = 20, f: Filtros = {}, o: O = {}) => pagina<T.UtilizadorResponse>(rota('/api/v1/utilizadores'), p, tamanho, f, o),
  /** Só a equipa da NOSSA (sem agricultores). A API filtra um perfil de cada vez, por isso junta os três. */
  equipa: async (o: O = {}) => {
    const perfis: T.PerfilUtilizador[] = ['Gestor', 'Operador', 'Inspector']
    const listas = await Promise.all(perfis.map((perfil) => todas((p, t) => pagina<T.UtilizadorResponse>(rota('/api/v1/utilizadores'), p, t, { perfil }, o))))
    return listas.flat().sort((a, b) => (a.nomeCompleto ?? '').localeCompare(b.nomeCompleto ?? '', 'pt'))
  },
  criarUtilizador: (b: T.CriarUtilizadorRequest) => http.post<T.UtilizadorResponse>(rota('/api/v1/utilizadores'), b, { semRepeticao: true }),
  estadoUtilizador: (id: string, b: T.MudarEstadoUtilizadorRequest) => http.put<T.UtilizadorResponse>(rota('/api/v1/utilizadores/{id}/estado', { id }), b, { semRepeticao: true }),
  indemnizacoes: (o: O = {}) => http.get<T.IndemnizacaoListaResponse[]>(rota('/api/v1/indemnizacoes'), o),
}

// ---------- Dados climáticos (N08) ----------
export const dados = {
  fontesDeDados: (o: O = {}) => http.get<T.FontesDeDadosResponse>(rota('/api/v1/dados/fontes'), o),
  inametChirps: (estacao: string, cultura: T.Cultura, o: O = {}) => http.get<T.InametChirpsResponse>(rota('/api/v1/dados/fontes/inamet-chirps'), { ...o, query: { estacao, cultura } }),
  coberturaResumo: (o: O = {}) => http.get<T.CoberturaResumoResponse>(rota('/api/v1/cobertura/resumo'), o),
  coberturaMapa: (o: O = {}) => http.get<T.MapaCoberturaResponse>(rota('/api/v1/cobertura/mapa'), { ...o, query: { nivel: 'provincia' } }),
  qualidade: (o: O = {}) => http.get<T.QualidadeResumoResponse>(rota('/api/v1/qualidade/resumo'), o),
  quarentena: (o: O = {}) => http.get<T.LeituraQuarentenaResponse[]>(rota('/api/v1/eventos/inamet/quarentena'), o),
  decidirQuarentena: (id: string, b: T.DecisaoQuarentenaRequest) => http.post<void>(rota('/api/v1/eventos/inamet/quarentena/{id}/decisao', { id }), b, { semRepeticao: true }),
  conflitos: (estado?: string, o: O = {}) => http.get<T.ConflitoObservacaoResponse[]>(rota('/api/v1/qualidade/conflitos'), { ...o, query: { estado } }),
  resolverConflito: (id: string, b: T.ResolverConflitoRequest) => http.post<T.ConflitoObservacaoResponse>(rota('/api/v1/qualidade/conflitos/{id}/resolver', { id }), b, { semRepeticao: true }),
  backtests: (o: O = {}) => todas((p, t) => pagina<T.TrabalhoResponse>(rota('/api/v1/backtest'), p, t, {}, o)),
  calibracoes: (o: O = {}) => todas((p, t) => pagina<T.TrabalhoResponse>(rota('/api/v1/calibracao'), p, t, {}, o)),
  executarBacktest: (b: T.BacktestRequest) => http.post<T.TrabalhoResponse>(rota('/api/v1/backtest'), b, { semRepeticao: true }),
  executarCalibracao: (b: T.CalibracaoRequest) => http.post<T.TrabalhoResponse>(rota('/api/v1/calibracao/executar'), b, { semRepeticao: true }),
  fontes: (o: O = {}) => http.get<T.FonteResponse[]>(rota('/api/v1/fontes'), o),
  compararFontes: (id: string, filtros: { contra: string; regiao: T.RegiaoClimatica; inicio: string; fim: string }, o: O = {}) =>
    http.get<T.ComparacaoFontesResponse>(rota('/api/v1/fontes/{id}/comparacao', { id }), { ...o, query: filtros }),
  estacoes: (o: O = {}) => http.get<T.EstacaoResponse[]>(rota('/api/v1/estacoes'), o),
  /** Um ficheiro de cada vez (campo "ficheiro" + fonteId, provincia, municipio). Devolve a prévia; nada é gravado até aceitar o lote. */
}

// ---------- Regras e parâmetros (N05) ----------
export const regras = {
  produtos: (incluirInactivas = true, o: O = {}) => http.get<T.ProdutoResponse[]>(rota('/api/v1/produtos'), { ...o, query: { incluirInactivas } }),
  versoes: (id: string, o: O = {}) => http.get<T.ProdutoResponse[]>(rota('/api/v1/produtos/{id}/versoes', { id }), o),
  publicar: (id: string, b: T.NovaVersaoProdutoRequest) => http.post<T.ProdutoResponse>(rota('/api/v1/produtos/{id}/versoes', { id }), b, { semRepeticao: true }),
  risco: (o: O = {}) => http.get<T.RiscoLocalizacoesResponse>(rota('/api/v1/risco/localizacoes'), o),
  acumulacao: (o: O = {}) => http.get<T.AcumulacaoResponse>(rota('/api/v1/risco/acumulacao'), o),
  parametros: (f: { estado?: string; escopo?: string } = {}, o: O = {}) => http.get<T.ParametroActuarialResponse[]>(rota('/api/v1/parametros'), { ...o, query: f }),
  pendentesResumo: (o: O = {}) => http.get<T.ParametrosPendentesResumoResponse>(rota('/api/v1/parametros/pendentes/resumo'), o),
  doSeguro: (o: O = {}) => http.get<T.RegraSeguroResponse[]>(rota('/api/v1/parametros/seguro'), o),
  alterarDoSeguro: (b: T.AlterarRegrasSeguroRequest) => http.put<T.RegraSeguroResponse[]>(rota('/api/v1/parametros/seguro'), b, { semRepeticao: true }),
  versoesParametro: (codigo: string, o: O = {}) => http.get<T.ParametroVersaoResponse[]>(rota('/api/v1/parametros/{codigo}/versoes', { codigo }), o),
  alterarParametro: (codigo: string, b: T.AlterarParametroRequest) => http.put<T.ParametroActuarialResponse>(rota('/api/v1/parametros/{codigo}', { codigo }), b, { semRepeticao: true }),
}

// ---------- Trabalho de campo (Inspector) ----------
export const campo = {
  inicio: (o: O = {}) => http.get<T.InspectorInicioResponse>(rota('/api/v1/ecras/inspector-inicio'), o),
  missoes: (o: O = {}) => http.get<T.MissaoResponse[]>(rota('/api/v1/missoes'), o),
  missao: (id: string, o: O = {}) => http.get<T.MissaoResponse>(rota('/api/v1/missoes/{id}', { id }), o),
  contacto: (id: string, o: O = {}) => http.get<T.ContactoMissaoResponse>(rota('/api/v1/missoes/{id}/contacto', { id }), o),
  proporVisita: (id: string, b: T.ProporVisitaRequest, chave: string) => http.post<T.MissaoResponse>(rota('/api/v1/missoes/{id}/proposta-visita', { id }), b, { idempotencia: chave }),
  preparacao: (id: string, b: T.PreparacaoVisitaRequest, chave: string) => http.post<T.MissaoResponse>(rota('/api/v1/missoes/{id}/preparacao', { id }), b, { idempotencia: chave }),
  checkIn: (id: string, b: T.CheckInRequest, chave: string) => http.post<T.CheckInResponse>(rota('/api/v1/missoes/{id}/check-in', { id }), b, { idempotencia: chave }),
  iniciar: (id: string, chave: string) => http.post<T.MissaoResponse>(rota('/api/v1/missoes/{id}/iniciar', { id }), undefined, { idempotencia: chave }),
  impedimento: (id: string, b: T.ImpedimentoVisitaRequest, chave: string) => http.post<T.MissaoResponse>(rota('/api/v1/missoes/{id}/impedimento', { id }), b, { idempotencia: chave }),
  evidencias: (id: string, o: O = {}) => http.get<T.AnexoResponse[]>(rota('/api/v1/missoes/{id}/evidencias', { id }), o),
  enviarEvidencia: (id: string, f: FormData, chave: string) => http.post<T.AnexoResponse>(rota('/api/v1/missoes/{id}/evidencias', { id }), f, { idempotencia: chave }),
  conteudoEvidencia: (id: string, anexoId: string, o: O = {}) => http.get<Blob>(rota('/api/v1/missoes/{id}/evidencias/{anexoId}/conteudo', { id, anexoId }), { ...o, resposta: 'blob' }),
  apagarEvidencia: (id: string, anexoId: string, chave: string) => http.delete<void>(rota('/api/v1/missoes/{id}/evidencias/{anexoId}', { id, anexoId }), { idempotencia: chave }),
  relatorio: (id: string, o: O = {}) => http.get<T.RelatorioMissaoV2Response>(rota('/api/v1/missoes/{id}/relatorio', { id }), o),
  gravarRelatorio: (id: string, b: T.RelatorioMissaoV2Request, chave: string) => http.put<T.RelatorioMissaoV2Response>(rota('/api/v1/missoes/{id}/relatorio', { id }), b, { idempotencia: chave }),
  enviarRelatorio: (id: string, chave: string) => http.post<T.RelatorioMissaoV2Response>(rota('/api/v1/missoes/{id}/relatorio/enviar', { id }), undefined, { idempotencia: chave }),
  versoes: (id: string, o: O = {}) => http.get<T.RelatorioVersaoResponse[]>(rota('/api/v1/missoes/{id}/relatorio/versoes', { id }), o),
  complementos: (id: string, o: O = {}) => http.get<T.ComplementoMissaoResponse[]>(rota('/api/v1/missoes/{id}/complementos', { id }), o),
  sincronizacao: (o: O = {}) => http.get<T.SincronizacaoEstadoResponse>(rota('/api/v1/sincronizacao/estado'), o),
  notificacoes: (o: O = {}) => http.get<T.NotificacaoEquipaResponse[]>(rota('/api/v1/notificacoes-inspector'), o),
  marcarAvisoLido: (id: string) => http.post<T.NotificacaoEquipaResponse>(rota('/api/v1/notificacoes-inspector/{id}/lida', { id })),
}

// ---------- Demonstração (só fora de produção) ----------
export const demo = {
  fluxo: (c: string) => http.post<T.DemoFluxoResponse>(rota('/api/v1/demo/fluxo/{cenario}', { cenario: c }), undefined, { semRepeticao: true }),
  carteira: () => http.post<T.DemoCarteiraResponse>(rota('/api/v1/demo/carteira'), undefined, { semRepeticao: true }),
  sessao: (o: O = {}) => http.get<T.DemoSessaoResponse>(rota('/api/v1/demo/sessao'), o),
  repor: () => http.delete<T.DemoReporResponse>(rota('/api/v1/demo/sessao'), { semRepeticao: true }),
  criarApolice: (parcelaId: string) => http.post<T.DemoApoliceResponse>(rota('/api/v1/demo/sessao/parcelas/{parcelaId}/apolice', { parcelaId }), undefined, { semRepeticao: true }),
  injectar: (id: string, cenario: string) => http.post<T.DemoApoliceResponse>(rota('/api/v1/demo/sessao/apolices/{id}/chuva/{cenario}', { id, cenario }), undefined, { semRepeticao: true }),
  avancar: (id: string) => http.post<T.DemoApoliceResponse>(rota('/api/v1/demo/sessao/apolices/{id}/avancar', { id }), undefined, { semRepeticao: true }),
  reenviar: (id: string) => http.post<T.DemoApoliceResponse>(rota('/api/v1/demo/sessao/apolices/{id}/reenviar', { id }), undefined, { semRepeticao: true }),
  falhar: (id: string) => http.post<T.DemoApoliceResponse>(rota('/api/v1/demo/sessao/apolices/{id}/falha', { id }), undefined, { semRepeticao: true }),
  apolice: (id: string, o: O = {}) => http.get<T.DemoApoliceResponse>(rota('/api/v1/demo/sessao/apolices/{id}', { id }), o),
  concluir: (id: string) => http.post<T.DemoApoliceResponse>(rota('/api/v1/demo/sessao/propostas/{id}/concluir', { id }), undefined, { semRepeticao: true }),
  subirExcesso: (id: string) => http.post<T.DemoApoliceResponse>(rota('/api/v1/demo/sessao/apolices/{id}/excesso-sobe', { id }), undefined, { semRepeticao: true }),
  pagar: (id: string) => http.post<T.DemoApoliceResponse>(rota('/api/v1/demo/sessao/apolices/{id}/pagar', { id }), undefined, { semRepeticao: true }),
  percorrer: () => http.post<T.DemoPercursoResponse>(rota('/api/v1/demo/sessao/percorrer'), undefined, { semRepeticao: true }),
  apagar: () => http.delete<T.DemoRemocaoResponse>(rota('/api/v1/demo'), { semRepeticao: true }),
}
