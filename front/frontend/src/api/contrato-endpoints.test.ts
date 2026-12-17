import { describe, expect, it } from 'vitest'
import { existeNoContrato, rota } from './caminhos'
import fonte from './servicos.ts?raw'

/**
 * Os serviços só chamam endpoints (método + caminho) que existem em docs/openapi.json.
 * rota() já valida o caminho em tempo de compilação; aqui valida-se também o método.
 */
const PENDENTES = new Set<string>()

function chamadasDosServicos() {
  const http = /http\.(get|post|put|delete)(?:<[^>]*>)?\(rota\('([^']+)'/g
  const paginas = /pagina<[^>]*>\(rota\('([^']+)'/g
  return [
    ...[...fonte.matchAll(http)].map((m) => ({ metodo: m[1].toUpperCase(), caminho: m[2] })),
    ...[...fonte.matchAll(paginas)].map((m) => ({ metodo: 'GET', caminho: m[1] })),
  ]
}

describe('contrato de endpoints', () => {
  it('cada chamada de servicos.ts existe no openapi com o mesmo método', () => {
    const chamadas = chamadasDosServicos()
    expect(chamadas.length).toBeGreaterThan(80)
    const inventadas = chamadas.map((c) => `${c.metodo} ${c.caminho}`).filter((k) => !PENDENTES.has(k) && !existeNoContrato(k.split(' ')[0], k.split(' ')[1]))
    expect(inventadas).toEqual([])
  })

  it('rota() preenche parâmetros e codifica-os', () => {
    expect(rota('/api/v1/missoes/{id}/evidencias/{anexoId}/conteudo', { id: 'm 1', anexoId: 'a/2' })).toBe('/api/v1/missoes/m%201/evidencias/a%2F2/conteudo')
    expect(rota('/api/v1/painel/resumo')).toBe('/api/v1/painel/resumo')
  })

  it('reconhece caminhos que não existem', () => {
    expect(existeNoContrato('POST', '/api/v1/sincronizacao/lote')).toBe(false)
    expect(existeNoContrato('GET', '/api/v1/sincronizacao/estado')).toBe(true)
    expect(existeNoContrato('GET', '/api/v1/eventos/sinistros')).toBe(true)
  })
})
