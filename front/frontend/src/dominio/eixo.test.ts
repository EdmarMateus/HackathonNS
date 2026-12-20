import { describe, expect, it } from 'vitest'
import { escalaDoEixo } from './eixo'

describe('escalaDoEixo', () => {
  it.each([[873, 1000, 200], [200, 200, 50], [4.2, 5, 1], [1_250_000, 1_250_000, 250_000], [0, 1, 0.2]])('maior %d → máximo %d, passo %d', (maior, maximo, passo) => {
    const e = escalaDoEixo(maior)
    expect(e.maximo).toBeCloseTo(maximo)
    expect(e.marcas[1]).toBeCloseTo(passo)
    expect(e.marcas[0]).toBe(0)
    expect(e.marcas.length).toBeLessThanOrEqual(6)
  })
})
