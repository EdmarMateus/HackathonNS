import { criarStore, useStore } from './store'
import { invalidarCacheLeituras } from '../api/http'

/**
 * Versão dos dados: sobe quando chega algo novo (consola demo, notificação,
 * leitura). Todos os usePedido dependem dela, por isso os ecrãs abertos
 * recarregam sozinhos e o pluviómetro sobe sem refresh.
 */
export const dadosStore = criarStore(0)
export const useVersaoDados = () => useStore(dadosStore)
export const dadosMudaram = () => { invalidarCacheLeituras(); dadosStore.set((v) => v + 1) }

/** Toasts curtos (aria-live), p. ex. quando chega uma notificação. */
export type Toast = { id: number; titulo: string; texto?: string; tom?: 'chuva' | 'folha' | 'milho' | 'laterite' }
export const toastStore = criarStore<Toast[]>([])
export const useToasts = () => useStore(toastStore)
let n = 0
export function mostrarToast(t: Omit<Toast, 'id'>) {
  const id = ++n
  toastStore.set((l) => [...l.slice(-2), { ...t, id }])
  window.setTimeout(() => toastStore.set((l) => l.filter((x) => x.id !== id)), 6000)
}
