/** Gráfico do índice (Anexo A.5): faixas em % da normal, a partir dos limites gravados na apólice. */
import type { LimiteApolice } from '../api/openapi-tipos'

export interface Faixa { de: number; ate: number; nome: string; regra: string; classe: string }

/** Verde entre o 1.º limite de seca e o 1.º de excesso; amarelo, laranja e vermelho para a seca; azuis para o excesso. */
export function faixasDoIndice(limites: LimiteApolice[], maximo: number): Faixa[] {
  const por = (tipo: string) => limites.filter((l) => l.tipo === tipo).sort((a, b) => (a.grau ?? 0) - (b.grau ?? 0))
  const seca = por('Seca'), excesso = por('Excesso')
  const p = (l?: LimiteApolice) => l?.limitePct ?? 0
  return [
    ...seca.map((l, i) => ({ de: p(seca[i + 1]), ate: p(l), nome: l.nome ?? '', regra: `menos de ${p(l)}%`, classe: `seca-${l.grau}` })).reverse(),
    { de: p(seca[0]), ate: excesso.length ? p(excesso[0]) : maximo, nome: 'Normal', regra: excesso.length ? `${p(seca[0])} a ${p(excesso[0])}%` : `${p(seca[0])}% ou mais`, classe: 'normal' },
    ...excesso.map((l, i) => ({ de: p(l), ate: i + 1 < excesso.length ? p(excesso[i + 1]) : maximo, nome: l.nome ?? '', regra: `mais de ${p(l)}%`, classe: `excesso-${l.grau}` })),
  ]
}

const DIA = 86_400_000
/** Posição de uma data no período, de 0 a 1. */
export const posicao = (data: string, inicio: string, fim: string) => (Date.parse(data) - Date.parse(inicio)) / Math.max(DIA, Date.parse(fim) - Date.parse(inicio))
