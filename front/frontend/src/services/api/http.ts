/**
 * Cliente HTTP mínimo sobre `fetch`.
 *
 * A URL base vem de `VITE_API_URL` (ver `.env.example`). Os erros do backend
 * chegam como ProblemDetails `{ status, detail }` e são convertidos em `ApiError`
 * com uma mensagem que já se pode mostrar ao agricultor.
 */

const BASE_URL = (import.meta.env.VITE_API_URL ?? 'http://localhost:5003').replace(/\/+$/, '')

export class ApiError extends Error {
  readonly status: number

  constructor(status: number, message: string) {
    super(message)
    this.name = 'ApiError'
    this.status = status
  }

  /** Verdadeiro quando o endpoint ainda não existe no servidor (P2 por publicar). */
  get endpointEmFalta() {
    return this.status === 404 || this.status === 405 || this.status === 501
  }
}

type Query = Record<string, string | number | boolean | null | undefined>

type RequestOptions = {
  query?: Query
  body?: unknown
  signal?: AbortSignal
}

function buildUrl(path: string, query?: Query) {
  const url = new URL(`${BASE_URL}${path}`)
  for (const [key, value] of Object.entries(query ?? {})) {
    if (value !== undefined && value !== null && value !== '') url.searchParams.set(key, String(value))
  }
  return url.toString()
}

async function request<T>(method: string, path: string, options: RequestOptions = {}): Promise<T> {
  let response: Response
  try {
    response = await fetch(buildUrl(path, options.query), {
      method,
      headers: options.body === undefined ? { Accept: 'application/json' } : { Accept: 'application/json', 'Content-Type': 'application/json' },
      body: options.body === undefined ? undefined : JSON.stringify(options.body),
      signal: options.signal,
    })
  } catch (error) {
    if (error instanceof DOMException && error.name === 'AbortError') throw error
    throw new ApiError(0, 'Sem ligação ao servidor. Verifique a rede e tente de novo.')
  }

  if (!response.ok) throw new ApiError(response.status, await readErrorMessage(response))
  if (response.status === 204) return undefined as T
  return (await response.json()) as T
}

async function readErrorMessage(response: Response) {
  try {
    const problem = (await response.json()) as { detail?: string; title?: string; errors?: Record<string, string[]> }
    const validation = problem.errors ? Object.values(problem.errors).flat().join(' ') : ''
    return problem.detail || validation || problem.title || `Erro ${response.status}`
  } catch {
    return `Erro ${response.status}`
  }
}

export const http = {
  get: <T>(path: string, options?: Omit<RequestOptions, 'body'>) => request<T>('GET', path, options),
  post: <T>(path: string, body?: unknown, options?: Omit<RequestOptions, 'body'>) => request<T>('POST', path, { ...options, body }),
  delete: <T>(path: string, options?: Omit<RequestOptions, 'body'>) => request<T>('DELETE', path, options),
}

/**
 * Para endpoints P2 ainda não publicados: se o servidor responder 404/405/501
 * devolve `fallback` em vez de falhar, para o ecrã mostrar o estado vazio.
 */
export async function orFallback<T>(call: Promise<T>, fallback: T): Promise<T> {
  try {
    return await call
  } catch (error) {
    if (error instanceof ApiError && error.endpointEmFalta) return fallback
    throw error
  }
}
