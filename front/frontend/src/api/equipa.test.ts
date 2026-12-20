import { afterEach, describe, expect, it, vi } from 'vitest'
import { staff } from './servicos'

afterEach(() => vi.unstubAllGlobals())

describe('staff.equipa', () => {
  it('pede só os perfis da NOSSA, nunca agricultores, e lê todas as páginas', async () => {
    const pedidos: string[] = []
    vi.stubGlobal('fetch', vi.fn(async (u: string | URL | Request) => {
      const q = new URL(u instanceof Request ? u.url : String(u), 'http://localhost').searchParams
      const perfil = q.get('perfil')!, pagina = Number(q.get('pagina'))
      pedidos.push(`${perfil}:${pagina}`)
      const total = perfil === 'Operador' ? 101 : 1
      const n = perfil === 'Operador' && pagina === 1 ? 100 : 1
      const itens = Array.from({ length: n }, (_, i) => ({ id: `${perfil}-${pagina}-${i}`, nomeCompleto: perfil, perfil }))
      return new Response(JSON.stringify({ itens, pagina, tamanho: 100, total }), { status: 200, headers: { 'content-type': 'application/json' } })
    }))
    const equipa = await staff.equipa()
    expect(equipa).toHaveLength(103)
    expect(pedidos.sort()).toEqual(['Gestor:1', 'Inspector:1', 'Operador:1', 'Operador:2'])
  })
})
