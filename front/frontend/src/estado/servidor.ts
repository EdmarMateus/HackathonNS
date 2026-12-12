import { criarStore, useStore } from './store'

/**
 * Estado da ligação ao servidor, para a faixa "A acordar o servidor".
 * O Render (plano free) adormece: o primeiro pedido pode demorar até 1 minuto.
 */
export type EstadoServidor = {
  /** Pedidos em curso há mais de 3 s. */
  lentos: number
  /** Tentativas de repetição em curso (cold start ou falha de rede). */
  aRepetir: number
  ultimoOk: number | null
  ultimoErro: string | null
}

export const servidorStore = criarStore<EstadoServidor>({ lentos: 0, aRepetir: 0, ultimoOk: null, ultimoErro: null })
export const useServidor = () => useStore(servidorStore)

export function marcarLento(delta: 1 | -1) {
  servidorStore.set((s) => ({ ...s, lentos: Math.max(0, s.lentos + delta) }))
}
export function marcarRepeticao(delta: 1 | -1) {
  servidorStore.set((s) => ({ ...s, aRepetir: Math.max(0, s.aRepetir + delta) }))
}
export function marcarOk() {
  servidorStore.set((s) => ({ ...s, ultimoOk: Date.now(), ultimoErro: null }))
}
export function marcarErro(mensagem: string) {
  servidorStore.set((s) => ({ ...s, ultimoErro: mensagem }))
}
