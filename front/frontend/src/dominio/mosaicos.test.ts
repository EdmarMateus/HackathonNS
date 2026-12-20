import { describe, expect, it } from 'vitest'
import { LADO, mosaicosEmVolta, paraPixeis } from './mosaicos'

describe('mosaicos do mapa', () => {
  it('o ponto 0,0 fica no meio do mundo', () => {
    const p = paraPixeis({ lat: 0, lon: 0 }, 1)
    expect(p.x).toBeCloseTo(LADO)
    expect(p.y).toBeCloseTo(LADO)
  })
  it('cobre o centro com o mosaico certo do Huambo', () => {
    const l = mosaicosEmVolta({ lat: -12.7761, lon: 15.7392 }, 15, '{z}/{x}/{y}')
    expect(l).toHaveLength(15)
    const meio = l.find((m) => m.dx <= 0 && m.dx > -LADO && m.dy <= 0 && m.dy > -LADO)!
    expect(meio.url).toBe('15/17816/17556')
  })
})
