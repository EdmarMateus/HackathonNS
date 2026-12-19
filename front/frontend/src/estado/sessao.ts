/**
 * Sessão real (I1): identidade vinda de GET /auth/eu com o access token em memória e o refresh em sessionStorage (api/tokens.ts).
 * Nada de identidade é guardado em localStorage: só a preferência "primeiro acesso visto".
 * Perfis do servidor → área da UI: Cliente → agricultor (a UI diz "Agricultor"), Gestor e Operador → nossa, Inspector → inspector.
 */
import { armazenamento, criarStore, useStore } from './store'
import { auth } from '../api/servicos'
import { limparCopias } from '../campo/copiaLocal'
import { invalidarCacheLeituras } from '../api/http'
import { aoTerminarSessao, definirSessao, limparTokens, refreshActual, renovar, temRefresh } from '../api/tokens'
import type { EuResponse, PerfilUtilizador } from '../api/openapi-tipos'

export type Perfil = 'agricultor' | 'nossa' | 'inspector'

export type Sessao = {
  estado: 'a-verificar' | 'anonimo' | 'autenticado'
  eu: EuResponse | null
  perfil: Perfil | null
  papel: PerfilUtilizador | null
  nome: string
  agricultorId: string | null
  primeiroAcessoVisto: boolean
}

const CHAVE_VISTO = 'cadelabs.primeiroAcessoVisto'
const vazia = (): Sessao => ({ estado: 'anonimo', eu: null, perfil: null, papel: null, nome: '', agricultorId: null,
  primeiroAcessoVisto: armazenamento.ler<boolean>(CHAVE_VISTO, false) })

export const sessaoStore = criarStore<Sessao>({ ...vazia(), estado: temRefresh() ? 'a-verificar' : 'anonimo' })
export const useSessao = () => useStore(sessaoStore)

export const ROTULO_PAPEL: Record<PerfilUtilizador, string> = { Cliente: 'Agricultor', Gestor: 'Gestor', Operador: 'Operador', Inspector: 'Inspector' }

export function areaDoPapel(p: PerfilUtilizador | null | undefined): Perfil | null {
  if (p === 'Cliente') return 'agricultor'
  if (p === 'Gestor' || p === 'Operador') return 'nossa'
  if (p === 'Inspector') return 'inspector'
  return null
}

export const rotaInicial = (p: Perfil | null) => (p ? `/${p}` : '/')

function aplicarEu(eu: EuResponse) {
  invalidarCacheLeituras()
  const papel = eu.perfil ?? null
  sessaoStore.set((s) => ({ ...s, estado: 'autenticado', eu, papel, perfil: areaDoPapel(papel), nome: eu.nomeCompleto || eu.email || '',
    agricultorId: eu.agricultorId ?? null }))
}

function anonimo() {
  invalidarCacheLeituras()
  limparCopias()
  sessaoStore.set(() => vazia())
}

aoTerminarSessao(anonimo)

/** Ao arrancar: com refresh guardado, renova e lê /auth/eu; sem ele, anónimo. */
export async function retomarSessao(esperas: number[] = [2000, 5000, 12000]) {
  for (let i = 0; ; i++) {
    if (!temRefresh()) { anonimo(); return }
    try {
      if (await renovar()) { aplicarEu(await auth.eu()); return }
    } catch { /* trata-se abaixo como falha passageira */ }
    // 429/5xx/rede: o refresh continua guardado e válido; espera e tenta de novo antes de desistir.
    if (!temRefresh() || i >= esperas.length) { anonimo(); return }
    await new Promise((r) => setTimeout(r, esperas[i]))
  }
}

export async function entrar(email: string, palavraPasse: string) {
  definirSessao(await auth.entrar({ email, palavraPasse }))
  const eu = await auth.eu()
  aplicarEu(eu)
  return areaDoPapel(eu.perfil)
}

export async function terminarSessao() {
  const r = refreshActual()
  limparTokens()
  anonimo()
  if (r) await auth.sair(r).catch(() => { /* o refresh expira sozinho; localmente a sessão já terminou */ })
}

export function marcarPrimeiroAcessoVisto() {
  armazenamento.gravar(CHAVE_VISTO, true)
  sessaoStore.set((s) => ({ ...s, primeiroAcessoVisto: true }))
}

/** O utilizador tem esta permissão (de /auth/eu)? Os botões escondem-se; o servidor volta a verificar. */
export function temPermissao(s: Sessao, permissao: string) {
  return s.eu?.permissoes?.includes(permissao) ?? false
}
