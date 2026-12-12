import { useEffect, useState } from 'react'
import { ApiError, cotacoesApi, parcelasApi } from '../../services/api'
import type { CotacaoResponse, ParcelaResponse } from '../../services/api'

type Remote<T> = { data: T; loading: boolean; error: string }

function messageOf(error: unknown) {
  return error instanceof ApiError ? error.message : 'Não foi possível obter a cotação.'
}

/** Parcelas disponíveis para cotar. Lista vazia enquanto carrega ou se falhar. */
export function useParcelas(): Remote<ParcelaResponse[]> {
  const [state, setState] = useState<Remote<ParcelaResponse[]>>({ data: [], loading: true, error: '' })

  useEffect(() => {
    const controller = new AbortController()
    parcelasApi.listar(undefined, { signal: controller.signal })
      .then((data) => setState({ data, loading: false, error: '' }))
      .catch((error: unknown) => {
        if (!controller.signal.aborted) setState({ data: [], loading: false, error: messageOf(error) })
      })
    return () => controller.abort()
  }, [])

  return state
}

/**
 * Pede a cotação sempre que a parcela ou a data de sementeira mudam.
 * O pedido anterior é cancelado para não mostrar uma cotação desactualizada.
 */
export function useCotacao(parcelaId: string, dataSementeira: string): Remote<CotacaoResponse | null> & { retry: () => void } {
  const [attempt, setAttempt] = useState(0)
  const [result, setResult] = useState<{ key: string; data: CotacaoResponse | null; error: string }>({ key: '', data: null, error: '' })
  const enabled = Boolean(parcelaId && dataSementeira)
  const key = enabled ? `${parcelaId}|${dataSementeira}|${attempt}` : ''

  useEffect(() => {
    if (!key) return
    const controller = new AbortController()
    cotacoesApi.criar({ parcelaId, dataSementeira }, { signal: controller.signal })
      .then((data) => setResult({ key, data, error: '' }))
      .catch((error: unknown) => {
        if (!controller.signal.aborted) setResult({ key, data: null, error: messageOf(error) })
      })
    return () => controller.abort()
  }, [key, parcelaId, dataSementeira])

  // Enquanto a resposta não corresponder ao pedido actual, está a carregar e não mostra dados antigos.
  const current = result.key === key
  return {
    data: current ? result.data : null,
    error: current ? result.error : '',
    loading: enabled && !current,
    retry: () => setAttempt((value) => value + 1),
  }
}
