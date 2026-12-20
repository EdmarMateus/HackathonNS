import type { NotificacaoResponse } from '../../api/openapi-tipos'
import { contemTexto } from '../../dominio/busca'

export type EstadoAviso = 'todas' | 'por-ler' | 'lidas'
export type FiltroAvisos = { texto: string; estado: EstadoAviso; tipo: string }

/** Busca sem acentos nem maiúsculas: todas as palavras têm de aparecer no título, na mensagem ou no tipo. */
export function filtrarAvisos(lista: NotificacaoResponse[], { texto, estado, tipo }: FiltroAvisos) {
  return lista.filter((n) => {
    if (estado !== 'todas' && !!n.lida !== (estado === 'lidas')) return false
    if (tipo && n.tipo !== tipo) return false
    return contemTexto(texto, [n.titulo, n.mensagem, n.tipoNome])
  })
}
