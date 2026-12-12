import { useCallback, useEffect, useRef, useState } from 'react'
import { ApiErro } from '../api'
import { useModo } from '../estado/modo'
import { useVersaoDados } from '../estado/dados'

export type Pedido<T> = { dados: T | undefined; erro: string; aCarregar: boolean; recarregar: () => void }

/** Mensagem legível para o ecrã: nunca um erro técnico cru. */
export function mensagemErro(e: unknown, omissao = 'Não foi possível carregar.') {
  if (e instanceof ApiErro) return e.message
  return omissao
}

/**
 * Carrega dados com cancelamento: a mudança de dependências (ou de modo
 * servidor/contingência) cancela o pedido anterior. Mantém os dados antigos
 * à vista enquanto recarrega, para o ecrã não piscar.
 */
export function usePedido<T>(carregar: ((signal: AbortSignal) => Promise<T>) | null, deps: unknown[]): Pedido<T> {
  const { contingencia } = useModo()
  const versaoDados = useVersaoDados()
  const [estado, setEstado] = useState<{ chave: string; dados?: T; erro: string }>({ chave: '', erro: '' })
  const [versao, setVersao] = useState(0)
  const fn = useRef(carregar)
  useEffect(() => { fn.current = carregar })
  const chave = carregar ? JSON.stringify([...deps, contingencia, versao, versaoDados]) : ''

  useEffect(() => {
    if (!chave || !fn.current) return
    const c = new AbortController()
    fn.current(c.signal)
      .then((dados) => setEstado({ chave, dados, erro: '' }))
      .catch((e: unknown) => { if (!c.signal.aborted) setEstado((s) => ({ chave, dados: s.dados, erro: mensagemErro(e) })) })
    return () => c.abort()
  }, [chave])

  const recarregar = useCallback(() => setVersao((v) => v + 1), [])
  return { dados: estado.dados, erro: estado.chave === chave ? estado.erro : '', aCarregar: !!chave && estado.chave !== chave, recarregar }
}

/**
 * Repete `accao` a cada `ms` só com a página visível. Não acumula pedidos:
 * a próxima volta só começa quando a anterior terminou.
 */
export function usePolling(accao: (signal: AbortSignal) => Promise<unknown>, ms: number, activo = true) {
  const ref = useRef(accao)
  useEffect(() => { ref.current = accao })
  useEffect(() => {
    if (!activo) return
    let parado = false
    let temporizador = 0
    let controlador: AbortController | null = null
    const volta = async () => {
      if (parado) return
      if (document.visibilityState === 'visible') {
        controlador = new AbortController()
        try { await ref.current(controlador.signal) } catch { /* o ecrã mostra o erro no próximo carregamento */ }
      }
      if (!parado) temporizador = window.setTimeout(volta, ms)
    }
    const aoMudarVisibilidade = () => {
      if (document.visibilityState === 'visible') { window.clearTimeout(temporizador); void volta() }
    }
    temporizador = window.setTimeout(volta, ms)
    document.addEventListener('visibilitychange', aoMudarVisibilidade)
    return () => {
      parado = true
      window.clearTimeout(temporizador)
      controlador?.abort()
      document.removeEventListener('visibilitychange', aoMudarVisibilidade)
    }
  }, [ms, activo])
}
