/**
 * Listas paginadas (agricultores, propostas, apólices, eventos/sinistros, cobranças, pagamentos, fila, utilizadores…).
 * Regra: enviar SEMPRE `pagina` e `tamanho`. Sem eles o backend devolve o array antigo (compatibilidade).
 * Resposta: { itens, pagina, tamanho, total }. Tamanho máximo 100 (Paineis:TamanhoMaximoPagina).
 */
import { http, type Opcoes, type Query } from './http'

export const TAMANHO_OMISSAO = 20
export const TAMANHO_MAXIMO = 100

export type Pagina<T> = { itens: T[]; pagina: number; tamanho: number; total: number }

export type PedidoPagina = { pagina?: number; tamanho?: number; filtros?: Query }

/** Lê uma página. Se o servidor devolver um array (rota sem paginação), embrulha-o numa página única. */
export async function obterPagina<T>(caminho: string, p: PedidoPagina = {}, o: Omit<Opcoes, 'query'> = {}): Promise<Pagina<T>> {
  const pagina = Math.max(1, Math.trunc(p.pagina ?? 1))
  const tamanho = Math.min(TAMANHO_MAXIMO, Math.max(1, Math.trunc(p.tamanho ?? TAMANHO_OMISSAO)))
  const r = await http.get<Pagina<T> | T[]>(caminho, { ...o, query: { ...p.filtros, pagina, tamanho } })
  if (Array.isArray(r)) return { itens: r, pagina: 1, tamanho: r.length, total: r.length }
  return { itens: r?.itens ?? [], pagina: r?.pagina ?? pagina, tamanho: r?.tamanho ?? tamanho, total: r?.total ?? 0 }
}

export function totalPaginas(p: Pick<Pagina<unknown>, 'tamanho' | 'total'>) {
  return p.tamanho > 0 ? Math.max(1, Math.ceil(p.total / p.tamanho)) : 1
}
