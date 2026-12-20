import { describe, expect, it } from 'vitest'
import { areaHa, centroDe, deGeoJson, paraGeoJson, provinciaEm, temPoligono, type LimitesPiloto } from './geometria'

// 0,001° × 0,001° no equador: cerca de 111,2 m de lado = 1,24 ha (o mesmo caso do teste do servidor).
const quadrado = [{ lat: 0, lon: 15 }, { lat: 0, lon: 15.001 }, { lat: 0.001, lon: 15.001 }, { lat: 0.001, lon: 15 }]

describe('geometria da lavra', () => {
  it('mede a área de um polígono', () => {
    expect(areaHa(quadrado)).toBeCloseTo(1.236, 2)
    expect(areaHa(quadrado.slice(0, 2))).toBe(0)
  })
  it('dá o meio dos cantos', () => expect(centroDe(quadrado)).toEqual({ lat: 0.0005, lon: 15.0005 }))
  it('faz GeoJSON em [longitude, latitude] e lê-o de volta', () => {
    expect(paraGeoJson([{ lat: -14.12, lon: 16.43 }])).toEqual({ type: 'Point', coordinates: [16.43, -14.12] })
    expect(paraGeoJson(quadrado.slice(0, 2))).toBeNull()
    const p = paraGeoJson(quadrado)
    expect(p?.coordinates[0]).toHaveLength(5)
    expect(deGeoJson(JSON.stringify(p))).toEqual(quadrado)
  })
  it('diz em que província do piloto cai um ponto', () => {
    const limites: LimitesPiloto = { features: [{ properties: { provincia: 'Huila' }, geometry: { type: 'Polygon', coordinates: [[[13, -16], [16, -16], [16, -13], [13, -13], [13, -16]]] } }] }
    expect(provinciaEm({ lat: -14.9, lon: 13.5 }, limites)).toBe('Huila')
    expect(provinciaEm({ lat: -8.8, lon: 13.2 }, limites)).toBe('')
  })
  it('só um contorno conta como parcela marcada', () => {
    expect(temPoligono(JSON.stringify(paraGeoJson(quadrado)))).toBe(true)
    expect(temPoligono(JSON.stringify(paraGeoJson([quadrado[0]])))).toBe(false)
    expect(temPoligono(null)).toBe(false)
  })
  it('geometria em falta ou ilegível fica vazia', () => {
    expect(deGeoJson(null)).toEqual([])
    expect(deGeoJson('{')).toEqual([])
  })
})
