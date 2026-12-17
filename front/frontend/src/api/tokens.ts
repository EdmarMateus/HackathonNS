/**
 * Tokens da sessão JWT (docs/seguranca.md §3): access 15 min, refresh 7 dias com rotação.
 *
 * - Access token: só em memória (variável de módulo). Perde-se ao recarregar; recupera-se pelo refresh.
 * - Refresh token: sessionStorage (o armazenamento mais restrito acessível ao JS: só este separador,
 *   apagado ao fechar). O backend devolve-o no corpo, não em cookie HttpOnly.
 * - Nunca vão para URLs nem para logs (este módulo não escreve na consola).
 * - Renovação única em voo (single-flight): pedidos simultâneos esperam pela mesma renovação,
 *   para não reutilizar um refresh já rodado (isso revoga a família inteira: RefreshReutilizado).
 */
import type { PerfilUtilizador, SessaoResponse } from './openapi-tipos'
import { BASE_URL } from './config'

const CHAVE_REFRESH = 'cadelabs.auth.r'
/** Renova quando faltam menos de 30 s para expirar. */
const MARGEM_MS = 30_000

type Estado = { accessToken: string | null; expiraEm: number; perfil: PerfilUtilizador | null }

let estado: Estado = { accessToken: null, expiraEm: 0, perfil: null }
let renovacao: Promise<boolean> | null = null
const ouvintesFim = new Set<() => void>()

function armazem(): Storage | null {
  try {
    return typeof window === 'undefined' ? null : window.sessionStorage
  } catch {
    return null
  }
}

function lerRefresh() {
  return armazem()?.getItem(CHAVE_REFRESH) ?? null
}

function gravarRefresh(r: string | null) {
  const a = armazem()
  if (!a) return
  if (r) a.setItem(CHAVE_REFRESH, r)
  else a.removeItem(CHAVE_REFRESH)
}

/** Guarda a sessão devolvida por POST /auth/entrar ou /auth/renovar. */
export function definirSessao(s: SessaoResponse) {
  if (!s.accessToken) throw new Error('Resposta de sessão sem access token.')
  estado = { accessToken: s.accessToken, expiraEm: s.expiraEm ? Date.parse(s.expiraEm) : Date.now() + 14 * 60_000, perfil: s.perfil ?? null }
  gravarRefresh(s.refreshToken ?? null)
}

/** Apaga os tokens locais (o servidor revoga em POST /auth/sair). */
export function limparTokens() {
  estado = { accessToken: null, expiraEm: 0, perfil: null }
  gravarRefresh(null)
}

export const temRefresh = () => lerRefresh() !== null
export const temAccessToken = () => estado.accessToken !== null
export const perfilDoToken = () => estado.perfil
/** Para POST /auth/sair (revoga o refresh). */
export const refreshActual = () => lerRefresh()

/** Chamado quando a sessão acaba sem remédio (refresh inválido/expirado/revogado). */
export function aoTerminarSessao(f: () => void) {
  ouvintesFim.add(f)
  return () => { ouvintesFim.delete(f) }
}

function sessaoTerminou() {
  limparTokens()
  for (const f of ouvintesFim) f()
}

/** Renova com o refresh guardado. true = há access token novo. Single-flight. */
export function renovar(): Promise<boolean> {
  renovacao ??= (async () => {
    const refreshToken = lerRefresh()
    if (!refreshToken) return false
    try {
      const r = await fetch(`${BASE_URL}/api/v1/auth/renovar`, {
        method: 'POST',
        headers: { Accept: 'application/json', 'Content-Type': 'application/json' },
        body: JSON.stringify({ refreshToken }),
        credentials: 'omit',
        cache: 'no-store',
      })
      if (r.ok) {
        definirSessao((await r.json()) as SessaoResponse)
        return true
      }
      if (r.status === 401) {
        let codigo: string | undefined
        try { codigo = ((await r.json()) as { codigo?: string }).codigo } catch { /* sem corpo */ }
        // Outro separador renovou ao mesmo tempo (tolerância do servidor): não terminar a sessão.
        if (codigo === 'RENOVACAO_CONCORRENTE') return false
        sessaoTerminou()
        return false
      }
      // 429/5xx: a sessão pode continuar válida; não apagar o refresh.
      return false
    } catch {
      return false
    }
  })().finally(() => { renovacao = null })
  return renovacao
}

/**
 * Access token pronto a usar: renova antes se faltar ou estiver a expirar e houver refresh.
 * null = pedido anónimo.
 */
export async function obterAccessToken(): Promise<string | null> {
  if (estado.accessToken && estado.expiraEm - Date.now() > MARGEM_MS) return estado.accessToken
  if (temRefresh()) await renovar()
  return estado.accessToken
}
