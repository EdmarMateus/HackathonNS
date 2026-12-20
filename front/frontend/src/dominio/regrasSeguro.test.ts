import { describe, expect, it } from 'vitest'
import { codigoNivel, errosDoConjunto, escrever, exemploPremio, GRAUS, ler, TODAS, type Valores } from './regrasSeguro'

const V: Valores = {
  LAMBDA_PADRAO: 0.3, LAMBDA_PRUDENTE: 0.4, ENCARGO_GESTAO_PCT: 10, ENCARGO_DISTRIBUICAO_PCT: 10, ENCARGO_MARGEM_PCT: 5, IMPOSTOS_PCT: 0,
  TAXA_COMERCIAL_MAX_PCT: 12, PREMIO_MINIMO_AOA: 5000, CAPITAL_MIN_AOA: 50_000, CAPITAL_MAX_AOA: 10_000_000,
  ACUMULACAO_CELULA_MAX_AOA: 50_000_000, ACUMULACAO_REGIAO_MAX_AOA: 500_000_000,
  ...Object.fromEntries(GRAUS.flatMap(({ grau: g }) => [
    [codigoNivel('SECA', g, 'LIMITE'), [75, 60, 45][g - 1]], [codigoNivel('EXCESSO', g, 'LIMITE'), [140, 160, 180][g - 1]],
    [codigoNivel('SECA', g, 'INDEMNIZACAO'), [25, 50, 100][g - 1]], [codigoNivel('EXCESSO', g, 'INDEMNIZACAO'), [25, 50, 100][g - 1]],
  ])),
}

describe('regras do seguro', () => {
  it('faz a conta do Anexo A.3 e respeita a taxa máxima e o prémio mínimo', () => {
    const e = exemploPremio(1_000_000, 'medio', V)
    expect(e.aPagar).toBeCloseTo(101_333.33, 2) // (0,04 + 0,3 × 0,12) ÷ 0,75
    expect(e.puro + e.seguranca + e.gestao + e.distribuicao + e.margem).toBeCloseTo(e.aPagar, 1)
    expect([e.vende, exemploPremio(1_000_000, 'alto', V).vende]).toEqual([true, false])
    expect(exemploPremio(10_000, 'baixo', V)).toMatchObject({ aPagar: 5000, minimoAplicado: true })
  })

  it('aceita os valores do Anexo A e apanha combinações impossíveis', () => {
    expect(errosDoConjunto(V)).toEqual([])
    expect(errosDoConjunto({ ...V, SECA_1_LIMITE_PCT: 60 }).map((x) => x.tema)).toEqual(['indemnizacao'])
    expect(errosDoConjunto({ ...V, ENCARGO_MARGEM_PCT: 80 }).map((x) => x.tema)).toEqual(['premio'])
  })

  it('lê o que escreve e não confunde milhares com decimais', () => {
    for (const n of [0.3, 12, 5000, 500_000_000]) expect(ler(escrever(n))).toBe(n)
    expect([ler('5.000', 'Kz'), ler('0.35', 'λ'), ler('abc'), ler('')]).toEqual([5000, 0.35, null, null])
  })

  it('não repete regras entre temas', () => expect(new Set(TODAS.map((r) => r.codigo)).size).toBe(TODAS.length))
})
