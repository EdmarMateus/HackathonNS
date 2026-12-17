/**
 * Cliente HTTP sobre fetch.
 * - Base da API por variável de ambiente (api/config.ts), sem URL fixo.
 * - Authorization: Bearer com o access token em memória; renova pelo refresh antes de expirar
 *   e uma vez depois de um 401 (api/tokens.ts).
 * - Idempotency-Key opcional por pedido; os reenvios automáticos usam sempre a mesma chave.
 * - Render free: pedido > 3 s → faixa "A acordar o servidor"; 502/503/504 → repete com backoff (≈1 min).
 *   Falha de rede numa escrita só se repete com Idempotency-Key (sem ela não sabemos se chegou).
 * - Erros ProblemDetails (`codigo`) → ApiErro com mensagem legível (api/erros.ts).
 * - Nunca escreve tokens, corpos ou cabeçalhos na consola.
 */
import { marcarErro, marcarLento, marcarOk, marcarRepeticao } from '../estado/servidor'
import { BASE_URL } from './config'
import { ApiErro, erroDaResposta } from './erros'
import { obterAccessToken, renovar, temRefresh } from './tokens'
import { chaveValida } from './idempotencia'

export { BASE_URL } from './config'
export { ApiErro } from './erros'

const LIMIAR_LENTO_MS = 3000
const ESPERAS_MS = [1000, 2000, 4000, 8000, 16000, 16000]

export type Query = Record<string, string | number | boolean | null | undefined>
export type Opcoes = {
  query?: Query
  signal?: AbortSignal
  corpo?: unknown
  /** Não repetir automaticamente (acções que o utilizador repete à mão). */
  semRepeticao?: boolean
  /** Chave de idempotência da acção (escritas de campo e de pagamento). Reutilizar nos reenvios. */
  idempotencia?: string
  /** Pedido público sem Authorization (auth/entrar, catálogos). */
  semAuth?: boolean
  /** Formato da resposta: JSON (omissão) ou Blob (conteúdo de anexos). */
  resposta?: 'json' | 'blob'
}

function url(caminho: string, query?: Query) {
  const u = new URL(`${BASE_URL}${caminho}`, typeof window !== 'undefined' ? window.location.origin : 'http://localhost')
  for (const [k, v] of Object.entries(query ?? {})) if (v !== undefined && v !== null && v !== '') u.searchParams.set(k, String(v))
  return u.toString()
}

async function cabecalhos(o: Opcoes, temCorpoJson: boolean): Promise<Headers> {
  const h = new Headers({ Accept: o.resposta === 'blob' ? '*/*' : 'application/json' })
  if (temCorpoJson) h.set('Content-Type', 'application/json')
  if (o.idempotencia) {
    if (!chaveValida(o.idempotencia)) throw new ApiErro(400, 'Chave de idempotência inválida.', { codigo: 'IDEMPOTENCY_KEY_INVALIDA' })
    h.set('Idempotency-Key', o.idempotencia)
  }
  if (o.semAuth) return h
  const token = await obterAccessToken()
  // Só Bearer: o front nunca envia cabeçalhos X-Demo-* (autenticação por cabeçalho não existe fora dos testes do back).
  if (token) h.set('Authorization', `Bearer ${token}`)
  return h
}

const esperar = (ms: number, signal?: AbortSignal) => new Promise<void>((resolve, reject) => {
  const t = setTimeout(resolve, ms)
  signal?.addEventListener('abort', () => { clearTimeout(t); reject(new DOMException('Cancelado', 'AbortError')) }, { once: true })
})

async function ler<T>(r: Response, o: Opcoes): Promise<T> {
  if (r.status === 204) return undefined as T
  if (o.resposta === 'blob') return (await r.blob()) as T
  const texto = await r.text()
  return (texto ? JSON.parse(texto) : undefined) as T
}

async function pedido<T>(metodo: string, caminho: string, o: Opcoes = {}): Promise<T> {
  const formulario = typeof FormData !== 'undefined' && o.corpo instanceof FormData
  const temCorpoJson = o.corpo !== undefined && !formulario
  const corpo = o.corpo === undefined ? undefined : formulario ? (o.corpo as FormData) : JSON.stringify(o.corpo)
  const leitura = metodo === 'GET' || metodo === 'HEAD'
  // Sem chave, uma escrita que falhou na rede pode ter chegado ao servidor: não repetir às cegas.
  const repeteFalhaDeRede = leitura || Boolean(o.idempotencia)

  let lento = false
  const temporizador = setTimeout(() => { lento = true; marcarLento(1) }, LIMIAR_LENTO_MS)
  let repetindo = false
  let jaRenovou = false
  try {
    for (let tentativa = 0; ; tentativa++) {
      let resposta: Response | null = null
      try {
        resposta = await fetch(url(caminho, o.query), { method: metodo, headers: await cabecalhos(o, temCorpoJson), body: corpo, signal: o.signal, credentials: 'omit' })
      } catch (e) {
        if (e instanceof DOMException && e.name === 'AbortError') throw e
        if (e instanceof ApiErro) throw e
        if (!repeteFalhaDeRede) {
          const m = 'Sem ligação ao servidor. Confirme se a acção ficou registada antes de a repetir.'
          marcarErro(m)
          throw new ApiErro(0, m)
        }
      }

      if (resposta && resposta.status === 401 && !o.semAuth && !jaRenovou && temRefresh()) {
        jaRenovou = true
        if (await renovar()) { tentativa--; continue }
      }

      // 502/503/504 no Render = a app ainda não acordou; o pedido não chegou à API.
      const repetivel = resposta === null || [502, 503, 504].includes(resposta.status)
      if (!repetivel && resposta) {
        if (!resposta.ok) {
          const erro = await erroDaResposta(resposta)
          if (resposta.status >= 500) marcarErro(erro.message)
          throw erro
        }
        marcarOk()
        return await ler<T>(resposta, o)
      }
      if (o.semRepeticao || tentativa >= ESPERAS_MS.length) {
        const m = 'Não conseguimos falar com o servidor. Nada foi alterado. Verifique a rede e tente de novo.'
        marcarErro(m)
        throw new ApiErro(0, m)
      }
      if (!repetindo) { repetindo = true; marcarRepeticao(1) }
      await esperar(ESPERAS_MS[tentativa], o.signal)
    }
  } finally {
    clearTimeout(temporizador)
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

/** Para funções ainda não publicadas no servidor: 404/405/501 → valor vazio, em vez de erro. */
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
  await http.get<{ status: string }>('/health', { signal, semAuth: true })
}
