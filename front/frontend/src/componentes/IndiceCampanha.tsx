/** Índice de chuva da campanha (Anexo A.5): frase do estado, gráfico com as faixas dos níveis e tabela dos dias. Cliente e NOSSA. */
import { useState, type KeyboardEvent, type PointerEvent } from 'react'
import type { IndiceApoliceResponse, OrigemDia, PontoIndiceResponse } from '../api/openapi-tipos'
import { escalaDoEixo } from '../dominio/eixo'
import { EixoVertical, Legenda } from './GraficoColunas'
import { SinalGgpn } from './SinalGgpn'
import { data, mm, plural } from '../dominio/formato'
import { faixasDoIndice, posicao } from '../dominio/indice'

const ORIGEM: Record<OrigemDia, string> = { Principal: 'medido na fonte principal', Preenchido: 'em falta, preenchido com satélite', EmFalta: 'sem dados', Quarentena: 'em quarentena, não conta' }
const pct = (v?: number | null) => (v == null ? '—' : `${v.toLocaleString('pt-PT', { maximumFractionDigits: 1 })}%`)

export function IndiceCampanha({ d }: { d: IndiceApoliceResponse }) {
  const serie = d.serie ?? []
  const naoMedidos = serie.filter((p) => p.origem !== 'Principal')
  return (
    <section className="indice" aria-label="Índice de chuva da campanha">
      <p className="indice-frase" role="status">{d.frase}</p>
      {d.demonstracao && <p className="badge badge-chuva">Demonstração{d.nota ? `: ${d.nota}` : ''}</p>}
      {serie.length > 0 && <Grafico d={d} serie={serie} />}
      <p className="secundario pequeno">
        A linha é a chuva somada desde {data(d.inicio)}, em % da chuva normal de todo o período ({mm(d.normalMm ?? 0)}). Começa em zero e sobe com a chuva: as faixas de seca só contam no fim.
        {d.provisorio && ` A seca decide-se a ${data(d.determinacaoEm)}. O estado provisório não dá direito a pagamento.`}
      </p>
      <p className="secundario pequeno">Fonte: {d.fonte}. Comparação: {d.fonteConfirmacao}{d.confirmacaoPct != null && ` (${pct(d.confirmacaoPct)})`}.{naoMedidos.length > 0 && ` ${plural(naoMedidos.length, 'dia', 'dias')} sem medição da fonte principal, marcados na base do gráfico.`}</p>
      {d.sinalGgpn && <p className="indice-sinal"><strong>Sinal GGPN:</strong> <SinalGgpn s={d.sinalGgpn} /></p>}
      {serie.length > 0 && <details className="apolice-condicoes"><summary>Ver os dias em tabela</summary><div className="tabela-rolar indice-tabela"><table className="tabela"><thead><tr><th>Dia</th><th className="num">Chuva</th><th className="num">Índice</th><th>Origem</th></tr></thead><tbody>
        {serie.map((p) => <tr key={p.data}><td>{data(p.data)}</td><td className="num">{p.mm == null ? '—' : mm(p.mm)}</td><td className="num">{pct(p.indicePct)}</td><td>{ORIGEM[p.origem ?? 'Principal']}</td></tr>)}
      </tbody></table></div></details>}
    </section>
  )
}

function Grafico({ d, serie }: { d: IndiceApoliceResponse; serie: PontoIndiceResponse[] }) {
  const [activo, setActivo] = useState<number | null>(null)
  const maximo = Math.max(200, Math.ceil(Math.max(...serie.map((p) => p.indicePct ?? 0)) / 20) * 20)
  const faixas = faixasDoIndice(d.limites ?? [], maximo)
  const x = (p: PontoIndiceResponse) => posicao(p.data!, d.inicio!, d.fim!) * 100
  const y = (v: number) => 100 - (v / maximo) * 100
  const linha = serie.map((p, i) => `${i ? 'L' : 'M'}${x(p).toFixed(2)} ${y(p.indicePct ?? 0).toFixed(2)}`).join('')
  const ponto = activo == null ? serie[serie.length - 1] : serie[activo]
  function apontar(e: PointerEvent<HTMLDivElement>) {
    const r = e.currentTarget.getBoundingClientRect()
    const alvo = ((e.clientX - r.left) / r.width) * 100
    setActivo(serie.reduce((m, p, i) => (Math.abs(x(p) - alvo) < Math.abs(x(serie[m]) - alvo) ? i : m), 0))
  }
  function teclar(e: KeyboardEvent) {
    const passo = e.key === 'ArrowLeft' ? -1 : e.key === 'ArrowRight' ? 1 : 0
    if (!passo) return
    e.preventDefault()
    setActivo((i) => Math.min(serie.length - 1, Math.max(0, (i ?? serie.length - 1) + passo)))
  }
  const marcas = escalaDoEixo(maximo).marcas.filter((m) => m <= maximo)
  return (<>
    <div className="com-eixo"><div className="indice-eixo"><EixoVertical unidade="% da normal" marcas={marcas} maximo={maximo} /></div><div className="indice-grelha">
      <div className="indice-plano" tabIndex={0} role="img" aria-label={`Gráfico: ${d.frase}. Use as setas para ver cada dia.`}
        onPointerMove={apontar} onPointerDown={apontar} onPointerLeave={() => setActivo(null)} onKeyDown={teclar} onBlur={() => setActivo(null)}>
        {faixas.map((f) => <i key={f.classe} className={`indice-faixa ${f.classe}`} style={{ bottom: `${(f.de / maximo) * 100}%`, height: `${((f.ate - f.de) / maximo) * 100}%` }} />)}
        <svg viewBox="0 0 100 100" preserveAspectRatio="none" aria-hidden="true">
          {serie.filter((p) => p.origem !== 'Principal').map((p) => <rect key={p.data} x={x(p)} y={97} width={0.7} height={3} className="indice-falha" />)}
          <path d={linha} className="indice-linha" vectorEffect="non-scaling-stroke" />
        </svg>
        {activo != null && <i className="indice-mira" style={{ left: `${x(ponto)}%` }} />}
        <i className="indice-ponto" style={{ left: `${x(ponto)}%`, top: `${y(ponto.indicePct ?? 0)}%` }} />
        {activo != null && <div className={`indice-dica${x(ponto) > 55 ? ' esquerda' : ''}`} style={{ left: `${x(ponto)}%` }}><strong>{pct(ponto.indicePct)} da normal</strong><span>{data(ponto.data)} · {ponto.mm == null ? 'sem dados' : mm(ponto.mm)}</span><span>{ORIGEM[ponto.origem ?? 'Principal']}</span></div>}
      </div>
      <ul className="indice-nomes">{faixas.map((f) => <li key={f.classe} style={{ bottom: `${((f.de + f.ate) / 2 / maximo) * 100}%` }}><i className={f.classe} /><span>{f.nome}<small>{f.regra}</small></span></li>)}</ul>
      <div className="indice-datas"><span>{data(d.inicio)}</span><span>{data(d.fim)}</span></div>
    </div></div>
    <Legenda itens={[['linha-indice', 'Chuva acumulada, em % da normal'], ...(serie.some((p) => p.origem !== 'Principal') ? [['indice-legenda-falha', 'Dia sem medição da fonte principal'] as [string, string]] : [])]} />
  </>)
}
