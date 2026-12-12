/**
 * Calculadores puros, com os MESMOS números e regras do backend
 * (PremioCalculator e IndemnizacaoCalculator). Servem o simulador, o mock e a
 * conferência visual. Nunca substituem o valor devolvido pela API.
 */
import { arredondar } from './formato'

export type ParametrosPremio = { taxa: number; margemPercentual: number; impostoPercentual: number }

export type ResultadoPremio = { puro: number; margem: number; imposto: number; total: number }

/**
 * Puro = Capital × Taxa; Margem = Puro × Margem%; Imposto = (Puro + Margem) × Imposto%;
 * Total = soma das parcelas já arredondadas (2 casas, meio para cima).
 */
export function calcularPremio(capital: number, p: ParametrosPremio): ResultadoPremio {
  const puro = arredondar(capital * p.taxa)
  const margem = arredondar(puro * p.margemPercentual)
  const imposto = arredondar((puro + margem) * p.impostoPercentual)
  return { puro, margem, imposto, total: arredondar(puro + margem + imposto) }
}

export type FaseParametros = { pesoCapital: number; gatilhoMm: number; saidaMm: number }

/** Severidade = clamp((Gatilho − P) / (Gatilho − Saída), 0, 1). */
export function severidade(p: number, gatilho: number, saida: number) {
  if (p >= gatilho) return 0
  if (p <= saida) return 1
  return (gatilho - p) / (gatilho - saida)
}

/** Valor da fase = Capital × Peso × Severidade (2 casas). */
export function valorFase(capital: number, fase: FaseParametros, acumuladoMm: number) {
  return arredondar(capital * fase.pesoCapital * severidade(acumuladoMm, fase.gatilhoMm, fase.saidaMm))
}

/** Máximo da fase = Capital × Peso. */
export function maximoFase(capital: number, fase: FaseParametros) {
  return arredondar(capital * fase.pesoCapital)
}

/** Total = Σ valores das fases, limitado ao capital. */
export function totalIndemnizacao(capital: number, valores: number[]) {
  return Math.min(arredondar(valores.reduce((s, v) => s + v, 0)), capital)
}

export const COBERTURA_MINIMA = 0.8
export const TOLERANCIA_DIAS_DADOS = 10

export type EstadoFase = 'EmObservacao' | 'Fechada' | 'SuspensaDadosInsuficientes'

/**
 * Estado da fase pela regra do back: fecha com todos os dias, ou quando a janela
 * terminou (há leitura no último dia, ou passaram 10 dias do fim) com ≥ 80% dos dias.
 * Terminada com menos de 80% → suspensa (sem valor; nunca zero artificial).
 */
export function estadoFase(diasComDados: number, diasJanela: number, temLeituraNoUltimoDia: boolean, diasDepoisDoFim: number): EstadoFase {
  const terminou = temLeituraNoUltimoDia || diasDepoisDoFim > TOLERANCIA_DIAS_DADOS
  if (diasComDados >= diasJanela || (terminou && diasComDados / diasJanela >= COBERTURA_MINIMA)) return 'Fechada'
  return terminou ? 'SuspensaDadosInsuficientes' : 'EmObservacao'
}

/** Passos legíveis do cálculo de uma fase, no mesmo formato do back. */
export function passosFase(capital: number, fase: FaseParametros & { nome?: string }, p: number) {
  const g = fase.gatilhoMm
  const s = fase.saidaMm
  const sev = severidade(p, g, s)
  const v = valorFase(capital, fase, p)
  return { severidade: sev, valor: v, maximo: maximoFase(capital, fase), g, s }
}
