import { describe, expect, it } from 'vitest'
import { calcularPremio, estadoFase, maximoFase, severidade, totalIndemnizacao, valorFase } from './calculadores'
import { aoa, data, mm, percentagem, somarDias, valor } from './formato'

const produtoMilho = { taxa: 0.042, margemPercentual: 0.28, impostoPercentual: 0.03 }
const fase2 = { pesoCapital: 0.6, gatilhoMm: 90, saidaMm: 30 }

describe('prémio (caso de ouro do back)', () => {
  it('capital 500 000 → 21 000 / 5 880 / 806,40 / 27 686,40', () => {
    expect(calcularPremio(500_000, produtoMilho)).toEqual({ puro: 21_000, margem: 5_880, imposto: 806.4, total: 27_686.4 })
  })
})

describe('indemnização por fase', () => {
  it('fase 2 com 44 mm (gatilho 90, saída 30, peso 0,6) → 230 000', () => {
    expect(valorFase(500_000, fase2, 44)).toBe(230_000)
  })
  it('fase 2 com 112 mm → 0', () => {
    expect(valorFase(500_000, fase2, 112)).toBe(0)
  })
  it('na saída ou abaixo paga o máximo da fase', () => {
    expect(valorFase(500_000, fase2, 30)).toBe(300_000)
    expect(valorFase(500_000, fase2, 0)).toBe(maximoFase(500_000, fase2))
  })
  it('severidade é limitada entre 0 e 1', () => {
    expect(severidade(90, 90, 30)).toBe(0)
    expect(severidade(10, 90, 30)).toBe(1)
    expect(severidade(60, 90, 30)).toBeCloseTo(0.5)
  })
  it('o total nunca passa do capital', () => {
    expect(totalIndemnizacao(500_000, [300_000, 300_000])).toBe(500_000)
    expect(totalIndemnizacao(500_000, [0, 230_000])).toBe(230_000)
  })
})

describe('qualidade de dados (regra dos 80%)', () => {
  it('janela completa fecha', () => expect(estadoFase(30, 30, true, 0)).toBe('Fechada'))
  it('janela terminada com 24/30 dias (80%) fecha', () => expect(estadoFase(24, 30, true, 0)).toBe('Fechada'))
  it('janela terminada com 18/30 dias fica suspensa, nunca zero', () => expect(estadoFase(18, 30, false, 11)).toBe('SuspensaDadosInsuficientes'))
  it('janela a decorrer fica em observação', () => expect(estadoFase(10, 30, false, -20)).toBe('EmObservacao'))
})

describe('formatação igual à do back', () => {
  it('valores', () => {
    expect(aoa(27_686.4)).toBe('27 686,40 AOA')
    expect(valor(500_000)).toBe('500 000')
    expect(valor(806.4)).toBe('806,40')
  })
  it('percentagem, mm e datas', () => {
    expect(percentagem(0.042)).toBe('4,2%')
    expect(mm(44)).toBe('44 mm')
    expect(mm(12.5)).toBe('12,5 mm')
    expect(data('2026-12-01')).toBe('01/12/2026')
    expect(somarDias('2026-12-31', 1)).toBe('2027-01-01')
  })
})

describe('formato: fuso Africa/Luanda e AOA', () => {
  it('instantes UTC mostram a hora de Luanda (UTC+1)', async () => {
    const { dataHora, data, hoje } = await import('./formato')
    expect(dataHora('2026-12-17T23:30:00Z')).toBe('18/12/2026 00:30')
    expect(data('2026-12-17T23:30:00Z')).toBe('18/12/2026')
    expect(hoje(new Date('2026-12-31T23:10:00Z'))).toBe('2027-01-01')
  })
  it('AOA com Intl pt-AO, código e 2 casas', async () => {
    const { aoa } = await import('./formato')
    expect(aoa(0)).toBe('0,00\u00a0AOA')
    expect(aoa(1_500_000, { casas: false })).toBe('1\u00a0500\u00a0000\u00a0AOA')
  })
})
