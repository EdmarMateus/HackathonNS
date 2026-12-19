import type { ReactNode } from 'react'
import { aoa } from '../dominio/formato'
import { Icone, type NomeIcone } from './Icone'

export type Qualificador = 'calculado' | 'autorizado' | 'pago' | 'estimativa' | 'maximo'
const QUALIFICADOR: Record<Qualificador, string> = {
  calculado: 'calculado, ainda não pago',
  autorizado: 'autorizado, ainda não pago',
  pago: 'pago (simulação)',
  estimativa: 'estimativa, não é decisão',
  maximo: 'máximo possível',
}

/** "27 686,40 AOA" com números tabulares. O qualificador evita chamar "recebido" a um valor calculado. */
export function ValorMonetario({ valor, qualificador, grande }: { valor: number; qualificador?: Qualificador; grande?: boolean }) {
  return (
    <span className={`valor-monetario${grande ? ' grande' : ''}`}>
      <span className="valor">{aoa(valor)}</span>
      {qualificador && <span className="qualificador">{QUALIFICADOR[qualificador]}</span>}
    </span>
  )
}

/** Frase em linguagem simples, com destaque calmo. */
export function MensagemSimples({ children, icone = 'chuva', tom = 'chuva' }: { children: ReactNode; icone?: NomeIcone; tom?: 'chuva' | 'milho' | 'folha' | 'laterite' }) {
  return <div className={`mensagem-simples tom-${tom}`}><Icone nome={icone} tamanho={22} /><div>{children}</div></div>
}

/** Fórmula visível, com os passos do cálculo. */
export function Formula({ titulo, formula, passos }: { titulo: string; formula?: string; passos: string[] }) {
  return (
    <section className="formula" aria-label={titulo}>
      <h3>{titulo}</h3>
      {formula && <p className="formula-geral"><code>{formula}</code></p>}
      <ol>{passos.map((p, i) => <li key={i}>{p}</li>)}</ol>
    </section>
  )
}

/** Aviso de risco de base: chuva da estação ≠ chuva da parcela. Nunca esconder. */
export function AvisoRiscoBase({ texto }: { texto: string }) {
  return (
    <aside className="aviso-risco" role="note" aria-labelledby="titulo-risco-base">
      <h3 id="titulo-risco-base"><Icone nome="aviso" tamanho={22} /> A chuva da referência não é a chuva da sua lavra</h3>
      <p>{texto}</p>
    </aside>
  )
}

/** Equivalências sempre dadas ao agricultor. */
export function Equivalencia() {
  return <p className="equivalencia"><Icone nome="info" tamanho={18} /> 1 mm de chuva = 1 litro de água em cada metro quadrado. 90 mm ≈ 9 baldes de 10 litros por metro quadrado.</p>
}

export function Definicao({ termo, children }: { termo: string; children: ReactNode }) {
  return <details className="definicao"><summary><Icone nome="info" tamanho={16} /> {termo}</summary><div>{children}</div></details>
}
