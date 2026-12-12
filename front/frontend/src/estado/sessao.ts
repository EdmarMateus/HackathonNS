import { armazenamento, criarStore, useStore } from './store'
import type { CenarioDemo, Guid } from '../api/tipos'

export type Perfil = 'agricultor' | 'nossa' | 'inspector'

export type Sessao = {
  perfil: Perfil | null
  nome: string
  agricultorId: Guid | null
  /** Cenário de demonstração carregado por último (para "Avançar 10 dias"). */
  cenario: CenarioDemo | null
  primeiroAcessoVisto: boolean
}

const CHAVE = 'cadelabs.sessao.v1'
const vazia: Sessao = { perfil: null, nome: '', agricultorId: null, cenario: null, primeiroAcessoVisto: false }

export const sessaoStore = criarStore<Sessao>({ ...vazia, ...armazenamento.ler<Partial<Sessao>>(CHAVE, {}) })
sessaoStore.subscribe(() => armazenamento.gravar(CHAVE, sessaoStore.get()))

export const useSessao = () => useStore(sessaoStore)

export function actualizarSessao(parcial: Partial<Sessao>) {
  sessaoStore.set((s) => ({ ...s, ...parcial }))
}

export function terminarSessao() {
  sessaoStore.set({ ...vazia, primeiroAcessoVisto: sessaoStore.get().primeiroAcessoVisto })
}

export const NOMES_PERFIL: Record<Perfil, string> = {
  agricultor: 'Agricultor',
  nossa: 'Funcionário NOSSA',
  inspector: 'Inspector',
}

export const NOME_OMISSAO: Record<Perfil, string> = {
  agricultor: 'Agricultor',
  nossa: 'Ana Sebastião (NOSSA)',
  inspector: 'Joaquim Muteka (Inspector)',
}
