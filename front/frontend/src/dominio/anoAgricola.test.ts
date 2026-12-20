import { describe, expect, it } from 'vitest'
import { posicaoNoAno } from './anoAgricola'

describe('posição no ano agrícola', () => {
  it('começa em Setembro e acaba em Agosto', () => {
    expect(posicaoNoAno('2026-09-01', false)).toBe(0)
    expect(posicaoNoAno('2027-08-31', true)).toBe(1)
  })
  it('cobertura de 1 de Novembro a 31 de Março ocupa cinco meses', () => {
    expect(posicaoNoAno('2026-11-01', false)).toBeCloseTo(2 / 12)
    expect(posicaoNoAno('2027-03-31', true)).toBeCloseTo(7 / 12)
  })
})
