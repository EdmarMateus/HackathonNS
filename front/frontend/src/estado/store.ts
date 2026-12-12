import { useSyncExternalStore } from 'react'

/** Store mínimo para estado global pequeno (sessão, modo, servidor), sem bibliotecas. */
export function criarStore<T>(inicial: T) {
  let valor = inicial
  const ouvintes = new Set<() => void>()
  return {
    get: () => valor,
    set(proximo: T | ((actual: T) => T)) {
      valor = typeof proximo === 'function' ? (proximo as (a: T) => T)(valor) : proximo
      ouvintes.forEach((o) => o())
    },
    subscribe(o: () => void) {
      ouvintes.add(o)
      return () => { ouvintes.delete(o) }
    },
  }
}

export type Store<T> = ReturnType<typeof criarStore<T>>

export function useStore<T>(store: Store<T>) {
  return useSyncExternalStore(store.subscribe, store.get, store.get)
}

/** localStorage com try/catch: em janela privada ou bloqueado, a app continua a funcionar. */
export const armazenamento = {
  ler<T>(chave: string, omissao: T): T {
    try {
      const bruto = window.localStorage.getItem(chave)
      return bruto ? (JSON.parse(bruto) as T) : omissao
    } catch {
      return omissao
    }
  },
  gravar(chave: string, valor: unknown) {
    try {
      window.localStorage.setItem(chave, JSON.stringify(valor))
    } catch {
      /* sem armazenamento: o estado fica só em memória */
    }
  },
}
