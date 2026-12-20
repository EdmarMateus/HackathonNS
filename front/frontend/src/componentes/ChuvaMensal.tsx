/** Chuva típica de cada mês (P50), com o período de cobertura e a melhor época para semear. Tudo calculado pela API. */
import type { ReactNode } from 'react'
import { agricultor } from '../api/servicos'
import type { ClimaMensalResponse, Cultura } from '../api/openapi-tipos'
import { data, mm, numero } from '../dominio/formato'
import { posicaoNoAno } from '../dominio/anoAgricola'
import { usePedido } from '../hooks/usePedido'
import { Conteudo } from './Estados'
import { GraficoColunas, type FaixaGrafico } from './GraficoColunas'

export function ChuvaMensal({ parcelaId, cultura }: { parcelaId: string; cultura?: Cultura }) {
  const p = usePedido((s) => agricultor.chuvaMensal(parcelaId, cultura, { signal: s }), [parcelaId, cultura])
  return <section className="chuva-mensal"><h3>Chuva ao longo do ano</h3><Conteudo pedido={p}>{(c) => <Grafico c={c} />}</Conteudo></section>
}

function Grafico({ c }: { c: ClimaMensalResponse }) {
  const meses = c.meses ?? [], s = c.sementeira
  const periodo = (x: { inicio?: string; fim?: string }) => `${data(x.inicio)} a ${data(x.fim)}`
  const faixa = (classe: string, titulo: string, x: { inicio?: string; fim?: string }): FaixaGrafico => ({ classe, titulo: `${titulo}: ${periodo(x)}`, inicio: posicaoNoAno(x.inicio!, false), fim: posicaoNoAno(x.fim!, true) })
  const cultura = (c.culturaNome ?? '').toLowerCase()
  const legenda: [string, ReactNode][] = [['chuva-p50', 'Chuva do mês (P50: em metade dos anos chove isto ou mais)']]
  if (c.cobertura) legenda.push(['faixa-cobertura', `Período de cobertura: ${periodo(c.cobertura)}`])
  if (s) legenda.push(['faixa-sementeira', `Melhor época para semear ${cultura}: ${periodo(s)}`])
  if (meses.some((m) => m.p50Mm == null)) legenda.push(['falta', 'Sem dados (não é zero)'])
  return <>
    {(c.frases ?? []).map((f) => <p key={f}>{f}</p>)}
    <GraficoColunas unidade="mm" larguraMinima={320} descricao={`Chuva típica de cada mês. ${(c.frases ?? []).join(' ')}`} legenda={legenda}
      faixas={[...(c.cobertura ? [faixa('faixa-cobertura', 'Período de cobertura', c.cobertura)] : []), ...(s ? [faixa('faixa-sementeira', 'Melhor época para semear', s)] : [])]}
      grupos={meses.map((m) => ({ chave: String(m.mes), rotulo: (m.nome ?? '').slice(0, 3), titulo: `${m.nome}: ${m.p50Mm == null ? 'sem dados' : mm(m.p50Mm)}`, colunas: [{ valor: m.p50Mm, classe: 'chuva-p50' }] }))} />
    <details><summary>Ver os números</summary><div className="tabela-rolar"><table className="tabela"><thead><tr><th>Mês</th><th className="num">Chuva (P50)</th><th className="num">Anos com dados</th></tr></thead>
      <tbody>{meses.map((m) => <tr key={m.mes}><td>{m.nome}</td><td className="num">{m.p50Mm == null ? 'sem dados' : mm(m.p50Mm)}</td><td className="num">{m.anos}</td></tr>)}</tbody></table></div></details>
    <p className="secundario pequeno">Fonte: {c.fonte}, {c.anoInicio} a {c.anoFim}. {s && <>Início das chuvas: primeiro dia, a partir de 1 de outubro, com 20 mm ou mais em 3 dias. Média de {s.anos} anos, mais ou menos {s.desvioDias} dias, medida em {s.estacao} (a {numero(s.distanciaKm ?? 0)} km). </>}É informação: não muda o prémio nem a indemnização.</p>
  </>
}
