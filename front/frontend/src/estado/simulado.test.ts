import { describe, expect, it } from 'vitest'
import { temMarcaDemo } from './simulado'

describe('temMarcaDemo', () => {
  it('reconhece as marcas do servidor', () => {
    for (const d of [{ numero: 'DEMO-2026-AB12CD34' }, [{ referencia: 'PROP-DEMO-1' }], { fonte: 'DEMO' }, { titulo: '[DEMO] Seca severa' }, { origemDados: 'demonstracao' }, { demonstracao: true }])
      expect(temMarcaDemo(d)).toBe(true)
  })
  it('não marca dados reais', () => {
    for (const d of [undefined, null, { numero: 'NS-2026-000001' }, { demonstracao: false }, { fonte: 'INAMET' }]) expect(temMarcaDemo(d)).toBe(false)
  })
})
