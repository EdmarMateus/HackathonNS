/** Chuva do ciclo face ao que a cultura precisa, e chuva típica de cada mês. Tudo calculado e explicado pela API. */
import type { ReactNode } from 'react'
import { agricultor } from '../api/servicos'
import type { AguaCulturaResponse, ClimaMensalResponse, Cultura } from '../api/openapi-tipos'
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
  const legenda: [string, ReactNode][] = [['chuva-p50', 'Chuva de um mês (em metade dos anos chove isto ou mais)']]
  if (c.cobertura) legenda.push(['faixa-cobertura', `Período de cobertura: ${periodo(c.cobertura)}`])
  if (s) legenda.push(['faixa-sementeira', `As chuvas costumam começar: ${periodo(s)}${s.longe ? ' (estação longe)' : ''}`])
  if (meses.some((m) => m.p50Mm == null)) legenda.push(['falta', 'Sem dados (não é zero)'])
  return <>
    {c.avisoLocal && <p className="estado estado-aviso" role="status">{c.avisoLocal}</p>}
    {c.agua && <AguaDaCultura a={c.agua} />}
    <h4>Como se reparte a chuva pelos meses</h4>
    <p className="secundario">Cada coluna é a chuva de um só mês. Para saber se chega para a planta somam-se os meses, da sementeira à colheita.</p>
    {(c.frases ?? []).map((f) => <p key={f}>{f}</p>)}
    <GraficoColunas unidade="mm" larguraMinima={320} descricao={`Chuva típica de cada mês. ${(c.frases ?? []).join(' ')}`} legenda={legenda}
      faixas={[...(c.cobertura ? [faixa('faixa-cobertura', 'Período de cobertura', c.cobertura)] : []), ...(s ? [faixa('faixa-sementeira', 'Começo habitual das chuvas', s)] : [])]}
      grupos={meses.map((m) => ({ chave: String(m.mes), rotulo: (m.nome ?? '').slice(0, 3), titulo: `${m.nome}: ${m.p50Mm == null ? 'sem dados' : mm(m.p50Mm)}`, colunas: [{ valor: m.p50Mm, classe: 'chuva-p50' }] }))} />
    <details><summary>Ver os números</summary><div className="tabela-rolar"><table className="tabela"><thead><tr><th>Mês</th><th className="num">Chuva do mês</th><th className="num">Anos com dados</th></tr></thead>
      <tbody>{meses.map((m) => <tr key={m.mes}><td>{m.nome}</td><td className="num">{m.p50Mm == null ? 'sem dados' : mm(m.p50Mm)}</td><td className="num">{m.anos}</td></tr>)}</tbody></table></div></details>
    <p className="secundario pequeno">Fonte: {c.fonte}, {c.anoInicio} a {c.anoFim}. {s && <>Início das chuvas: primeiro dia, a partir de 1 de outubro, com 20 mm ou mais em 3 dias. Média de {s.anos} anos, mais ou menos {s.desvioDias} dias, medida em {s.estacao} (a {numero(s.distanciaKm ?? 0)} km). </>}É informação: não muda o prémio nem a indemnização.</p>
  </>
}

/** Barra com o intervalo de que a cultura precisa e onde cai a chuva do ciclo, a explicação e as datas de sementeira comparadas. */
function AguaDaCultura({ a }: { a: AguaCulturaResponse }) {
  const p = a.principal, min = a.minMm ?? 0, max = a.maxMm ?? 0, total = p?.totalMm ?? 0
  const fundo = Math.max(max, total) * 1.15 || 1
  const pos = (v: number) => `${(v / fundo) * 100}%`
  return <div className="agua-cultura">
    <p className={`agua-titulo ${p?.situacao === 'Dentro' ? 'dentro' : 'fora'}`}><strong>{a.titulo}</strong></p>
    <div className="agua-barra" role="img" aria-label={`A cultura precisa de ${mm(min)} a ${mm(max)}; costuma chover ${mm(total)}.`}>
      <span className="agua-intervalo" style={{ left: pos(min), width: pos(max - min) }} /><i style={{ left: pos(total) }} />
    </div>
    <ul className="grafico-legenda"><li><i className="agua-intervalo" />Precisa: {numero(min)} a {mm(max)}</li><li><i className="agua-marca" />Costuma chover: {mm(Math.round(total))}</li></ul>
    <ul className="agua-explicacao">{(a.explicacao ?? []).map((t) => <li key={t}>{t}</li>)}</ul>
    <details><summary>Comparar datas para semear</summary><div className="tabela-rolar"><table className="tabela">
      <caption className="secundario">Chuva somada da sementeira à colheita ({a.cicloDias} dias), em média</caption>
      <thead><tr><th>Semear</th><th>Colher</th><th className="num">Chuva</th><th>Para a planta</th><th className="num">Anos com falta</th><th>Seguro</th></tr></thead>
      <tbody>{(a.epocas ?? []).map((e) => <tr key={e.sementeira}><td>{data(e.sementeira)}</td><td>{data(e.colheita)}</td><td className="num">{mm(Math.round(e.totalMm ?? 0))}</td><td>{e.situacaoNome}{e.aTempo === false && ', mas chega tarde'}</td><td className="num">{e.anosAbaixo} em {e.anos}</td><td>{e.coberta ? 'cobre o ciclo todo' : 'não cobre tudo'}</td></tr>)}</tbody>
    </table></div></details>
    <p className="secundario pequeno">Necessidade de água: {a.origem}. Conta só a chuva: não vê o solo, o frio nem as pragas. Confirme a data com os serviços agrícolas.</p>
  </div>
}
