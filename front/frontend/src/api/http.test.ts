import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { http } from './http'
import { ApiErro } from './erros'
import { definirSessao, limparTokens } from './tokens'
import { obterPagina } from './paginacao'
import { novaChaveIdempotencia, chaveValida } from './idempotencia'

type Chamada = { url: string; init: RequestInit }

function armazemFalso(): Storage {
  const m = new Map<string, string>()
  return {
    get length() { return m.size },
    clear: () => m.clear(),
    getItem: (k) => m.get(k) ?? null,
    key: (i) => [...m.keys()][i] ?? null,
    removeItem: (k) => { m.delete(k) },
    setItem: (k, v) => { m.set(k, v) },
  }
}

const json = (status: number, corpo: unknown) => new Response(JSON.stringify(corpo), { status, headers: { 'Content-Type': 'application/json' } })

let chamadas: Chamada[]
let respostas: Array<() => Response>

beforeEach(() => {
  chamadas = []
  respostas = []
  vi.stubGlobal('window', { sessionStorage: armazemFalso(), localStorage: armazemFalso(), location: { origin: 'http://localhost', search: '' } })
  vi.stubGlobal('fetch', vi.fn(async (url: string, init: RequestInit) => {
    chamadas.push({ url, init })
    const r = respostas.shift()
    if (!r) throw new Error(`Pedido inesperado: ${url}`)
    return r()
  }))
})

afterEach(() => {
  limparTokens()
  vi.useRealTimers()
  vi.unstubAllGlobals()
})

const cab = (c: Chamada, nome: string) => new Headers(c.init.headers).get(nome)

describe('http: erros', () => {
  it('403 SEPARACAO_DE_FUNCOES vira ApiErro com código e mensagem clara', async () => {
    respostas.push(() => json(403, { status: 403, detail: 'Separação de funções.', codigo: 'SEPARACAO_DE_FUNCOES' }))
    const e = await http.post('/api/v1/pagamentos/x/autorizar').catch((x: unknown) => x)
    expect(e).toBeInstanceOf(ApiErro)
    const erro = e as ApiErro
    expect(erro.status).toBe(403)
    expect(erro.separacaoDeFuncoes).toBe(true)
    expect(erro.message).toMatch(/outro gestor/)
  })

  it('400 de validação junta os erros por campo', async () => {
    respostas.push(() => json(400, { status: 400, title: 'Pedido inválido', errors: { data: ['A data é obrigatória.'] } }))
    const e = (await http.post('/api/v1/casos', {}).catch((x: unknown) => x)) as ApiErro
    expect(e.message).toBe('A data é obrigatória.')
    expect(e.erros.data).toEqual(['A data é obrigatória.'])
  })

  it('falha de rede numa escrita sem chave não repete', async () => {
    respostas.push(() => { throw new TypeError('rede') })
    const e = (await http.post('/api/v1/casos', {}).catch((x: unknown) => x)) as ApiErro
    expect(e.semLigacao).toBe(true)
    expect(chamadas).toHaveLength(1)
  })
})

describe('http: Idempotency-Key', () => {
  it('envia a chave e reutiliza-a no reenvio depois de 503', async () => {
    vi.useFakeTimers()
    const chave = novaChaveIdempotencia('checkin')
    respostas.push(() => new Response('', { status: 503 }), () => json(200, { ok: true }))
    const p = http.post('/api/v1/missoes/m1/check-in', { latitude: -14.9, longitude: 13.5 }, { idempotencia: chave })
    await vi.advanceTimersByTimeAsync(1500)
    await expect(p).resolves.toEqual({ ok: true })
    expect(chamadas.map((c) => cab(c, 'Idempotency-Key'))).toEqual([chave, chave])
  })

  it('gera chaves no formato aceite pelo servidor', () => {
    const k = novaChaveIdempotencia('pagamento simulado/x')
    expect(chaveValida(k)).toBe(true)
    expect(chaveValida('curta')).toBe(false)
  })
})

describe('http: autenticação', () => {
  it('envia Bearer, renova uma vez depois de 401 e repete o pedido', async () => {
    const futuro = new Date(Date.now() + 15 * 60_000).toISOString()
    definirSessao({ accessToken: 'a1', refreshToken: 'r1', expiraEm: futuro, perfil: 'Gestor' })
    respostas.push(
      () => json(401, { status: 401 }),
      () => json(200, { accessToken: 'a2', refreshToken: 'r2', expiraEm: futuro, perfil: 'Gestor' }),
      () => json(200, { itens: [] }),
    )
    await http.get('/api/v1/painel/resumo')
    expect(cab(chamadas[0], 'Authorization')).toBe('Bearer a1')
    expect(chamadas[1].url).toMatch(/\/api\/v1\/auth\/renovar$/)
    expect(JSON.parse(String(chamadas[1].init.body))).toEqual({ refreshToken: 'r1' })
    expect(cab(chamadas[2], 'Authorization')).toBe('Bearer a2')
    expect(window.sessionStorage.getItem('cadelabs.auth.r')).toBe('r2')
    // O token nunca vai no URL.
    expect(chamadas.every((c) => !c.url.includes('a1') && !c.url.includes('r1'))).toBe(true)
  })

  it('refresh recusado termina a sessão e apaga o refresh', async () => {
    definirSessao({ accessToken: 'a1', refreshToken: 'r1', expiraEm: new Date(Date.now() + 60 * 60_000).toISOString(), perfil: 'Cliente' })
    respostas.push(() => json(401, {}), () => json(401, { codigo: 'NAO_AUTENTICADO' }))
    const e = (await http.get('/api/v1/apolices').catch((x: unknown) => x)) as ApiErro
    expect(e.semSessao).toBe(true)
    expect(window.sessionStorage.getItem('cadelabs.auth.r')).toBeNull()
  })
})

describe('paginação', () => {
  it('envia sempre pagina e tamanho (máx. 100) e lê a página', async () => {
    respostas.push(() => json(200, { itens: [{ id: 1 }], pagina: 2, tamanho: 100, total: 101 }))
    const p = await obterPagina<{ id: number }>('/api/v1/agricultores', { pagina: 2, tamanho: 500, filtros: { q: 'Ana' } })
    const u = new URL(chamadas[0].url)
    expect(u.searchParams.get('pagina')).toBe('2')
    expect(u.searchParams.get('tamanho')).toBe('100')
    expect(u.searchParams.get('q')).toBe('Ana')
    expect(p).toEqual({ itens: [{ id: 1 }], pagina: 2, tamanho: 100, total: 101 })
  })

  it('embrulha um array antigo numa página', async () => {
    respostas.push(() => json(200, [{ id: 1 }, { id: 2 }]))
    const p = await obterPagina('/api/v1/propostas')
    expect(p.total).toBe(2)
  })
})
