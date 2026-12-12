import { armazenamento, criarStore, useStore } from './store'

/**
 * Modo contingência = adaptador mock (dados de exemplo em memória).
 * Activa-se por VITE_USE_MOCK=1, por ?mock=1 no endereço, ou pelo interruptor
 * da consola demo (fica guardado neste browser). ?mock=0 desliga.
 */
const CHAVE = 'cadelabs.modoContingencia'

function inicial() {
  try {
    const q = new URLSearchParams(window.location.search).get('mock')
    if (q === '1' || q === '0') {
      armazenamento.gravar(CHAVE, q === '1')
      return q === '1'
    }
  } catch {
    /* sem window.location em testes */
  }
  const env = import.meta.env.VITE_USE_MOCK
  if (env === '1' || env === 'true') return true
  return armazenamento.ler<boolean>(CHAVE, false)
}

export const modoStore = criarStore({ contingencia: inicial() })

export const useModo = () => useStore(modoStore)

export function definirContingencia(ligado: boolean) {
  armazenamento.gravar(CHAVE, ligado)
  modoStore.set({ contingencia: ligado })
}
