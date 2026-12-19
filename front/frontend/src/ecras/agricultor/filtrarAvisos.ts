import type { NotificacaoResponse } from '../../api/openapi-tipos'

export type EstadoAviso = 'todas' | 'por-ler' | 'lidas'
export type FiltroAvisos = { texto: string; estado: EstadoAviso; tipo: string }

const simples = (t: string) => t.normalize('NFD').replace(/\p{M}/gu, '').toLowerCase()

/** Busca sem acentos nem maiúsculas: todas as palavras têm de aparecer no título, na mensagem ou no tipo. */
export function filtrarAvisos(lista: NotificacaoResponse[], { texto, estado, tipo }: FiltroAvisos) {
  const palavras = simples(texto).split(/\s+/).filter(Boolean)
  return lista.filter((n) => {
    if (estado !== 'todas' && !!n.lida !== (estado === 'lidas')) return false
    if (tipo && n.tipo !== tipo) return false
    const alvo = simples([n.titulo, n.mensagem, n.tipoNome].filter(Boolean).join(' '))
    return palavras.every((p) => alvo.includes(p))
  })
}
