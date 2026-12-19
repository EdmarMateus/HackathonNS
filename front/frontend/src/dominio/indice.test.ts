import { describe, expect, it } from 'vitest'
import { faixasDoIndice, posicao } from './indice'
import type { LimiteApolice } from '../api/openapi-tipos'

const l = (tipo: 'Seca' | 'Excesso', grau: number, limitePct: number) => ({ tipo, grau, limitePct, nome: `${tipo} ${grau}` }) as LimiteApolice
const limites = [l('Excesso', 2, 160), l('Seca', 1, 75), l('Seca', 2, 60), l('Seca', 3, 45), l('Excesso', 1, 140), l('Excesso', 3, 180)]

describe('faixas do índice', () => {
  it('cobrem de 0 ao máximo sem buracos, com o verde entre 75 e 140%', () => {
    const f = faixasDoIndice(limites, 200)
    expect(f.map((x) => [x.de, x.ate])).toEqual([[0, 45], [45, 60], [60, 75], [75, 140], [140, 160], [160, 180], [180, 200]])
    expect(f.map((x) => x.classe)).toEqual(['seca-3', 'seca-2', 'seca-1', 'normal', 'excesso-1', 'excesso-2', 'excesso-3'])
  })
  it('coloca as datas no período', () => {
    expect(posicao('2026-11-01', '2026-11-01', '2026-11-11')).toBe(0)
    expect(posicao('2026-11-06', '2026-11-01', '2026-11-11')).toBe(0.5)
  })
})
