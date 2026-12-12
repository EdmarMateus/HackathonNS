/**
 * Cliente HTTP sobre fetch, pensado para o Render free:
 * - pedido > 3 s → faixa "A acordar o servidor" (estado/servidor);
 * - falha de rede ou 502/503/504 → repete com backoff (1, 2, 4, 8, 16, 16 s ≈ 1 min);
 * - cabeçalhos X-Demo-Perfil / X-Demo-Utilizador em todos os pedidos;
 * - erros do back (ProblemDetails) viram ApiErro com mensagem legível.
 */
import { sessaoStore } from '../estado/sessao'
import { marcarErro, marcarLento, marcarOk, marcarRepeticao } from '../estado/servidor'

export const BASE_URL = (import.meta.env.VITE_API_URL ?? 'https://cadelabs-api-dev.onrender.com').replace(/\/+$/, '')

const LIMIAR_LENTO_MS = 3000
const ESPERAS_MS = [1000, 2000, 4000, 8000, 16000, 16000]

export class ApiErro extends Error {
  readonly status: number
  constructor(status: number, mensagem: string) {
    super(mensagem)
    this.name = 'ApiErro'
    this.status = status
  }
  /** O endpoint ainda não existe no servidor (contrato proposto por publicar). */
  get naoDisponivel() {
    return this.status === 404 || this.status === 405 || this.status === 501
  }
}

type Query = Record<string, string | number | boolean | null | undefined>
export type Opcoes = { query?: Query; signal?: AbortSignal; corpo?: unknown; semRepeticao?: boolean }

function url(caminho: string, query?: Query) {
  const u = new URL(`${BASE_URL}${caminho}`)
  for (const [k, v] of Object.entries(query ?? {})) if (v !== undefined && v !== null && v !== '') u.searchParams.set(k, String(v))
  return u.toString()
}

/** Valores do enum PerfilActor do back. */
const PERFIL_SERVIDOR: Record<string, string> = { agricultor: 'Agricultor', nossa: 'FuncionarioNossa', inspector: 'Inspector' }

function cabecalhos(temCorpo: boolean): HeadersInit {
  const s = sessaoStore.get()
  const h: Record<string, string> = { Accept: 'application/json', 'X-Demo-Perfil': PERFIL_SERVIDOR[s.perfil ?? ''] ?? 'Sistema', 'X-Demo-Utilizador': encodeURIComponent(s.nome || 'demo') }
  if (temCorpo) h['Content-Type'] = 'application/json'
  return h
}

const esperar = (ms: number, signal?: AbortSignal) => new Promise<void>((resolve, reject) => {
  const t = window.setTimeout(resolve, ms)
  signal?.addEventListener('abort', () => { window.clearTimeout(t); reject(new DOMException('Cancelado', 'AbortError')) }, { once: true })
})

async function mensagemDeErro(r: Response) {
  try {
    const p = (await r.json()) as { detail?: string; title?: string; errors?: Record<string, string[]> }
    const validacao = p.errors ? Object.values(p.errors).flat().join(' ') : ''
    return p.detail || validacao || p.title || `O servidor respondeu ${r.status}.`
  } catch {
    return `O servidor respondeu ${r.status}.`
  }
}

async function pedido<T>(metodo: string, caminho: string, o: Opcoes = {}): Promise<T> {
  const temCorpo = o.corpo !== undefined
  let lento = false
  const temporizador = window.setTimeout(() => { lento = true; marcarLento(1) }, LIMIAR_LENTO_MS)
  let repetindo = false
  try {
    for (let tentativa = 0; ; tentativa++) {
      let resposta: Response | null = null
      try {
        resposta = await fetch(url(caminho, o.query), { method: metodo, headers: cabecalhos(temCorpo), body: temCorpo ? JSON.stringify(o.corpo) : undefined, signal: o.signal })
      } catch (e) {
        if (e instanceof DOMException && e.name === 'AbortError') throw e
      }
      // 502/503/504 no Render = a app ainda não acordou; o pedido não chegou à API, é seguro repetir.
      const repetivel = resposta === null || [502, 503, 504].includes(resposta.status)
      if (!repetivel && resposta) {
        if (!resposta.ok) {
          const erro = new ApiErro(resposta.status, await mensagemDeErro(resposta))
          if (resposta.status >= 500) marcarErro(erro.message)
          throw erro
        }
        marcarOk()
        if (resposta.status === 204) return undefined as T
        const texto = await resposta.text()
        return (texto ? JSON.parse(texto) : undefined) as T
      }
      if (o.semRepeticao || tentativa >= ESPERAS_MS.length) {
        const m = 'Não conseguimos falar com o servidor. Nada foi alterado. Verifique a rede ou active o modo contingência.'
        marcarErro(m)
        throw new ApiErro(0, m)
      }
      if (!repetindo) { repetindo = true; marcarRepeticao(1) }
      await esperar(ESPERAS_MS[tentativa], o.signal)
    }
  } finally {
    window.clearTimeout(temporizador)
    if (lento) marcarLento(-1)
    if (repetindo) marcarRepeticao(-1)
  }
}

export const http = {
  get: <T>(c: string, o?: Opcoes) => pedido<T>('GET', c, o),
  post: <T>(c: string, corpo?: unknown, o?: Opcoes) => pedido<T>('POST', c, { ...o, corpo }),
  put: <T>(c: string, corpo?: unknown, o?: Opcoes) => pedido<T>('PUT', c, { ...o, corpo }),
  delete: <T>(c: string, o?: Opcoes) => pedido<T>('DELETE', c, o),
}

/** Para endpoints do contrato proposto: 404/405/501 → valor vazio, em vez de erro. */
export async function ouVazio<T>(chamada: Promise<T>, vazio: T): Promise<T> {
  try {
    return await chamada
  } catch (e) {
    if (e instanceof ApiErro && e.naoDisponivel) return vazio
    throw e
  }
}

/** Acorda o Render: /health não toca na base de dados. */
export async function acordarServidor(signal?: AbortSignal) {
  await http.get<{ status: string }>('/health', { signal })
}
