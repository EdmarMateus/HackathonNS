import type { Api, FuncaoOpcional } from './contrato'
import { ApiErro, http, ouVazio } from './http'
import { FORMULAS } from '../dominio/formulas'
import type * as T from './tipos'
import * as A from './adaptadores'
import { criarStore } from '../estado/store'
import { dadosMudaram } from '../estado/dados'

const V = '/api/v1'

/**
 * Funções que só existem nas versões mais recentes do back. Começam desligadas
 * e uma sonda (GET /casos) liga-as quando o servidor já as tem. Missões e
 * fórmulas ainda não existem no back (ver PENDENCIAS.md).
 */
const NOVAS: FuncaoOpcional[] = ['casos', 'indemnizacoes', 'parametros', 'auditoria', 'cenarioC', 'carteira']
const capacidades = criarStore<Set<FuncaoOpcional>>(new Set())
let sonda: Promise<void> | null = null
export function sondarCapacidades() {
  sonda ??= http.get(`${V}/casos`, { query: { estado: 'Aberto' }, semRepeticao: true })
    .then(() => { capacidades.set(() => new Set(NOVAS)); dadosMudaram() })
    .catch(() => { sonda = null })
  return sonda
}

/** O back só aceita suspender/retomar como decisão de um caso da apólice. */
async function decidirNaApolice(indemnizacaoId: string, tipo: 'SuspenderPagamento' | 'RetomarPagamento', motivo: string | null) {
  const lista = await http.get<A.IndemnizacaoListaB[]>(`${V}/indemnizacoes`)
  const ind = lista.find((i) => i.id === indemnizacaoId)
  if (!ind) throw new ApiErro(404, 'Indemnização não encontrada. Recarregue a lista.')
  const casos = await http.get<A.CasoB[]>(`${V}/casos`, { query: { agricultorId: ind.agricultor.id } })
  let caso = casos.find((c) => c.apoliceId === ind.apolice.id && c.estado !== 'Concluido')
  caso ??= await http.post<A.CasoB>(`${V}/casos`, { agricultorId: ind.agricultor.id, apoliceId: ind.apolice.id, assunto: `Pagamento da indemnização ${ind.apolice.numero}`, descricao: motivo ?? 'Retomar o pagamento.' }, { semRepeticao: true })
  await http.post(`${V}/casos/${caso.id}/decisao`, { tipo, motivo }, { semRepeticao: true })
  const depois = await http.get<A.IndemnizacaoListaB[]>(`${V}/indemnizacoes`)
  return A.indemnizacaoListaDoServidor(depois.find((i) => i.id === indemnizacaoId) ?? ind)
}

function naoDisponivel(funcao: string): never {
  throw new ApiErro(501, `${funcao} ainda não existe no servidor. Active o modo contingência para demonstrar.`)
}

/** Client real: todos os endpoints do back + contrato proposto com fallback vazio. */
export const clientReal: Api = {
  origem: 'servidor',
  disponivel: (f) => { void sondarCapacidades(); return capacidades.get().has(f) },

  provincias: (o) => http.get(`${V}/provincias`, o),
  culturas: (o) => http.get(`${V}/culturas`, o),
  estacoes: (o) => http.get(`${V}/estacoes`, o),
  produtos: (o) => http.get(`${V}/produtos`, o),

  agricultores: (o) => http.get(`${V}/agricultores`, o),
  agricultor: (id, o) => http.get(`${V}/agricultores/${id}`, o),
  criarAgricultor: (c) => http.post(`${V}/agricultores`, c),
  fazendas: (agricultorId, o) => http.get(`${V}/fazendas`, { ...o, query: { agricultorId } }),
  criarFazenda: (c) => http.post(`${V}/fazendas`, c),
  parcelas: (fazendaId, o) => http.get(`${V}/parcelas`, { ...o, query: { fazendaId } }),
  criarParcela: (c) => http.post(`${V}/parcelas`, c),

  cotar: (p, o) => http.post(`${V}/cotacoes`, p, o),
  apolices: (agricultorId, o) => http.get(`${V}/apolices`, { ...o, query: { agricultorId } }),
  apolice: (id, o) => http.get(`${V}/apolices/${id}`, o),
  criarApolice: (p) => http.post(`${V}/apolices`, p, { semRepeticao: true }),
  pagarPremio: (id) => http.post(`${V}/apolices/${id}/pagamento-simulado`, undefined, { semRepeticao: true }),
  explicacao: (id, o) => http.get<T.Explicacao>(`${V}/apolices/${id}/explicacao`, o).then(A.explicacaoDoServidor),
  pagarIndemnizacao: (id) => http.post(`${V}/apolices/${id}/indemnizacao/pagamento-simulado`, undefined, { semRepeticao: true }),

  eventos: (limite = 50, o) => http.get(`${V}/eventos`, { ...o, query: { limit: limite } }),
  chuvaInamet: (c) => http.post(`${V}/eventos/inamet/chuva`, c),
  alertaGgpen: (a) => http.post(`${V}/eventos/ggpen/alerta`, a),
  notificacoes: (agricultorId, desde, o) => http.get(`${V}/notificacoes`, { ...o, query: { agricultorId, desde } }),
  marcarLida: (id) => http.post(`${V}/notificacoes/${id}/lida`),
  painel: (o) => http.get(`${V}/painel/resumo`, o),

  criarCenario: async (c, variante) => {
    if (c === 'C' && !capacidades.get().has('cenarioC')) naoDisponivel('O cenário C')
    const r = await http.post<T.DemoCenario>(`${V}/demo/cenarios/${c}`, undefined, { query: { variante } })
    return { ...r, explicacao: A.explicacaoDoServidor(r.explicacao) }
  },
  avancarCenario: async (c) => {
    const r = await http.post<T.DemoAvancar>(`${V}/demo/cenarios/${c}/avancar`)
    return { ...r, explicacao: A.explicacaoDoServidor(r.explicacao) }
  },
  limparDemo: () => http.delete(`${V}/demo`),
  carteiraFicticia: async () => {
    if (!capacidades.get().has('carteira')) naoDisponivel('A carteira fictícia')
    const r = await http.post<{ apolices: number }>(`${V}/demo/carteira`, undefined, { semRepeticao: true })
    return { apolicesCriadas: r.apolices }
  },

  casos: (f, o) => ouVazio(http.get<A.CasoB[]>(`${V}/casos`, { ...o, query: A.filtroCasosParaServidor(f), semRepeticao: true }).then((l) => l.map(A.casoDoServidor)), []),
  caso: (id, o) => ouVazio<T.Caso | null>(http.get<A.CasoB>(`${V}/casos/${id}`, { ...o, semRepeticao: true }).then(A.casoDoServidor), null),
  criarCaso: (c) => http.post<A.CasoB>(`${V}/casos`, { agricultorId: c.agricultorId, apoliceId: c.apoliceId ?? null, assunto: c.titulo, descricao: c.descricao }, { semRepeticao: true }).then(A.casoDoServidor),
  mensagemCaso: (id, texto, _autor, visivelAgricultor) => http.post<A.CasoB>(`${V}/casos/${id}/mensagens`, { texto, visivelAgricultor }, { semRepeticao: true }).then(A.casoDoServidor),
  decidirCaso: (id, codigo, motivo) => http.post<A.CasoB>(`${V}/casos/${id}/decisao`, { tipo: codigo, motivo }, { semRepeticao: true }).then(A.casoDoServidor),
  indemnizacoes: (o) => ouVazio(http.get<A.IndemnizacaoListaB[]>(`${V}/indemnizacoes`, { ...o, semRepeticao: true }).then((l) => l.map(A.indemnizacaoListaDoServidor)), []),
  autorizarIndemnizacao: async (id) => {
    const l = await http.get<A.IndemnizacaoListaB[]>(`${V}/indemnizacoes`)
    if (l.find((i) => i.id === id)?.estado === 'Suspensa') return decidirNaApolice(id, 'RetomarPagamento', null)
    return A.indemnizacaoListaDoServidor(await http.post<A.IndemnizacaoListaB>(`${V}/indemnizacoes/${id}/autorizar`, undefined, { semRepeticao: true }))
  },
  suspenderIndemnizacao: (id, motivo) => decidirNaApolice(id, 'SuspenderPagamento', motivo),
  pagarIndemnizacaoPorId: (id) => http.post<A.IndemnizacaoListaB>(`${V}/indemnizacoes/${id}/confirmar-pagamento-simulado`, undefined, { semRepeticao: true }).then(A.indemnizacaoListaDoServidor),
  versoesProduto: (id, o) => ouVazio(http.get<A.ProdutoB[]>(`${V}/produtos/${id}/versoes`, { ...o, semRepeticao: true }).then((l) => l.map(A.versaoDoServidor).sort((a, b) => b.versao - a.versao)), []),
  simularImpacto: async (id, p, o) => {
    const versao = (await http.get<A.ProdutoB[]>(`${V}/produtos`, o)).find((x) => x.id === id)?.versao ?? 1
    return ouVazio<T.ImpactoParametros | null>(http.post<A.ImpactoB>(`${V}/produtos/${id}/simular-impacto`, A.parametrosParaServidor(p), { ...o, semRepeticao: true }).then((r) => A.impactoDoServidor(r, versao)), null)
  },
  publicarVersao: (id, p, motivo) => http.post<A.ProdutoB>(`${V}/produtos/${id}/versoes`, { ...A.parametrosParaServidor(p), motivo }, { semRepeticao: true }).then(A.versaoDoServidor),
  auditoria: (o) => ouVazio(http.get<A.AuditoriaB[]>(`${V}/auditoria`, { ...o, query: { limit: 200 }, semRepeticao: true }).then((l) => l.map(A.auditoriaDoServidor)), []),
  missoes: (o) => ouVazio(http.get<T.Missao[]>(`${V}/missoes`, { ...o, semRepeticao: true }), []),
  missao: (id, o) => ouVazio<T.Missao | null>(http.get<T.Missao>(`${V}/missoes/${id}`, { ...o, semRepeticao: true }), null),
  enviarRelatorio: (id, r) => http.post(`${V}/missoes/${id}/relatorio`, r, { semRepeticao: true }),
  formulas: (o) => ouVazio(http.get<T.Formula[]>(`${V}/formulas`, { ...o, semRepeticao: true }), FORMULAS),
}
