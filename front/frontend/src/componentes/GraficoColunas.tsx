/** Gráfico de colunas comum a toda a aplicação: unidade e escala no eixo vertical e legenda das séries. Um valor em falta nunca é zero. */
import type { ReactNode } from 'react'
import { escalaDoEixo } from '../dominio/eixo'

export type Coluna = { valor?: number | null; classe?: string }
/** Período marcado por trás das colunas, em fracção da largura (0 a 1). */
export type FaixaGrafico = { classe: string; inicio: number; fim: number; titulo: string }
export type GrupoColunas = { chave: string; titulo: string; rotulo?: string; colunas: Coluna[] }

const escrever = (v: number) => v.toLocaleString('pt-PT', { maximumFractionDigits: 1 })

/** Eixo vertical com a unidade por cima e as marcas da escala. */
export function EixoVertical({ unidade, marcas, maximo, altura, formatar = escrever }: { unidade: string; marcas: number[]; maximo: number; altura?: number; formatar?: (v: number) => string }) {
  return <div className="eixo-vertical" aria-hidden="true" style={{ height: altura }}><strong>{unidade}</strong>{marcas.map((m) => <span key={m} style={{ bottom: `${(m / maximo) * 100}%` }}>{formatar(m)}</span>)}</div>
}

export function Legenda({ itens }: { itens: [classe: string, nome: ReactNode][] }) {
  return <ul className="grafico-legenda">{itens.map(([classe, nome]) => <li key={classe}><i className={classe} />{nome}</li>)}</ul>
}

export function GraficoColunas({ unidade, grupos, legenda, descricao, altura = 180, larguraMinima, maximo, inicio, fim, faixas = [] }: {
  unidade: string; grupos: GrupoColunas[]; legenda: [classe: string, nome: ReactNode][]; descricao: string
  altura?: number; larguraMinima?: number; maximo?: number; inicio?: string; fim?: string; faixas?: FaixaGrafico[]
}) {
  const escala = escalaDoEixo(maximo ?? Math.max(0, ...grupos.flatMap((g) => g.colunas.map((c) => c.valor ?? 0))))
  return <figure className="colunas">
    <div className="colunas-corpo">
      <EixoVertical unidade={unidade} marcas={escala.marcas} maximo={escala.maximo} altura={altura} />
      <div className="colunas-rolar"><div style={{ minWidth: larguraMinima }}>
        <div className="colunas-plano" role="img" aria-label={descricao} style={{ height: altura }}>
          {faixas.map((f) => <span key={f.classe} className={`colunas-faixa ${f.classe}`} title={f.titulo} style={{ left: `${f.inicio * 100}%`, width: `${(f.fim - f.inicio) * 100}%` }} />)}
          {escala.marcas.map((m) => <hr key={m} style={{ bottom: `${(m / escala.maximo) * 100}%` }} />)}
          {grupos.map((g) => <div className="colunas-grupo" key={g.chave} title={g.titulo}>{g.colunas.map((c, i) => <i key={i} className={`${c.classe ?? ''}${c.valor == null ? ' falta' : ''}`} style={c.valor == null ? undefined : { height: `${Math.min(100, (c.valor / escala.maximo) * 100)}%` }} />)}</div>)}
        </div>
        {grupos.some((g) => g.rotulo) && <div className="colunas-rotulos" aria-hidden="true">{grupos.map((g) => <span key={g.chave}>{g.rotulo}</span>)}</div>}
        {(inicio || fim) && <div className="colunas-extremos"><span>{inicio}</span><span>{fim}</span></div>}
      </div></div>
    </div>
    <Legenda itens={legenda} />
  </figure>
}
