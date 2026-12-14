import { describe, expect, it } from 'vitest'
import { erroArea, paraHectares, textoConversao } from './area'

describe('área (P5)', () => {
  it('converte para hectares', () => {
    expect(paraHectares(2.5, 'km2')).toBe(250)
    expect(paraHectares(20000, 'm2')).toBe(2)
    expect(paraHectares(0.02, 'km2')).toBe(2)
    expect(paraHectares(1234, 'm2')).toBe(0.1234)
  })
  it('mostra a conversão', () => {
    expect(textoConversao(2.5, 'km2')).toBe('2,5 km² = 250 ha')
    expect(textoConversao(2, 'ha')).toBe('2 ha')
  })
  it('recusa zero, menos de 1 m² e valores absurdos', () => {
    expect(erroArea(0, 'ha')).not.toBe('')
    expect(erroArea(0.4, 'm2')).toMatch(/pequena/)
    expect(erroArea(2000, 'km2')).toMatch(/100 000 ha/)
    expect(erroArea(3, 'ha', 2)).toMatch(/só restam 2 ha/)
    expect(erroArea(2, 'ha')).toBe('')
  })
})
