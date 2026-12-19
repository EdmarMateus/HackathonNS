import { createContext } from 'react'
import { criarStore, useStore } from './store'

/**
 * Dados do modo demonstração. O servidor põe a marca no próprio registo (apólice DEMO-…, PROP-DEMO-…, EVT-DEMO-…, fonte DEMO,
 * aviso [DEMO]), por isso basta procurá-la nos dados de cada ecrã para saber se a faixa SIMULADO tem de aparecer.
 */
const MARCA = /\bDEMO-|\[DEMO\]|"DEMO"|"demonstracao"(?!:false)/

export const temMarcaDemo = (dados: unknown) => dados !== undefined && !(dados instanceof Blob) && MARCA.test(JSON.stringify(dados) ?? '')

/** Verdadeiro dentro do ecrã (e não no topo: uma notificação no sino não marca todos os ecrãs). */
export const EcraPrincipal = createContext(false)

const aVista = criarStore(0)
export const useSimulado = () => useStore(aVista) > 0
export function mostrarSimulado() {
  aVista.set((n) => n + 1)
  return () => aVista.set((n) => n - 1)
}
