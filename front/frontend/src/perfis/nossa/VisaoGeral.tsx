import { Link } from 'react-router'
import { Conteudo } from '../../componentes/Estados'
import { Icone } from '../../componentes/Icone'
import { BarrasProvincia } from './Carteira'
import { calcularIndicadores, porProvincia, qualidadePorEstacao, type Indicador } from '../../dominio/indicadores'
import { aoa, data, percentagem } from '../../dominio/formato'
import { useCarteira } from './useCarteira'
import { MapaCarteira } from './MapaCarteira'
import type { Carteira } from '../../dominio/indicadores'

const ICONES_INDICADOR = { agricultores: 'pessoa', fazendas: 'planta', activas: 'escudo', premiosRecebidos: 'carteira', calculadas: 'moeda', casos: 'mensagem' } as const

function ValorIndicador({ i }: { i: Indicador }) {
  if (i.valor === null) return <span className="secundario">n/d</span>
  return <span className="valor">{i.formato === 'aoa' ? aoa(i.valor, { casas: false }) : i.formato === 'percentagem' ? percentagem(i.valor) : i.valor}</span>
}

/** Cada indicador abre a lista que o explica e tem um "i" com definição e fórmula. */
function LinhaIndicador({ i }: { i: Indicador }) {
  return (
    <tr>
      <th scope="row">
        <details className="info-indicador">
          <summary><span>{i.nome}</span> <Icone nome="info" tamanho={16} titulo={`O que é: ${i.nome}`} /></summary>
          <div><p>{i.definicao}</p><p><code>{i.formula}</code></p></div>
        </details>
      </th>
      <td className="num">{i.lista ? <Link to={i.lista}><ValorIndicador i={i} /></Link> : <ValorIndicador i={i} />}</td>
    </tr>
  )
}

function GraficoPremios({ carteira }: { carteira: Carteira }) {
  const agora = new Date()
  const meses = Array.from({ length: 6 }, (_, i) => new Date(agora.getFullYear(), agora.getMonth() - 5 + i, 1))
  const valores = meses.map((mes) => {
    const chave = `${mes.getFullYear()}-${String(mes.getMonth() + 1).padStart(2, '0')}`
    const apolices = carteira.apolices.filter((a) => a.dataAdesao.slice(0, 7) === chave && a.estado !== 'Recusada' && a.estado !== 'Cotada')
    return { rotulo: mes.toLocaleDateString('pt-PT', { month: 'short' }), emitidos: apolices.reduce((s, a) => s + a.premioTotal, 0), recebidos: apolices.filter((a) => a.estado === 'Activa' || a.estado === 'Encerrada').reduce((s, a) => s + a.premioTotal, 0) }
  })
  const max = Math.max(1, ...valores.flatMap((x) => [x.emitidos, x.recebidos]))
  const coords = (k: 'emitidos' | 'recebidos') => valores.map((x, i) => `${i * 160},${170 - (x[k] / max) * 150}`).join(' ')
  return <div className="nossa-grafico-wrap"><svg viewBox="0 0 800 205" role="img" aria-label="Prémios emitidos e recebidos nos últimos seis meses" className="nossa-grafico"><path d={`M ${coords('emitidos')} L 800 190 L 0 190 Z`} fill="rgb(35 127 83 / .10)" /><polyline points={coords('emitidos')} fill="none" stroke="#187b50" strokeWidth="3" /><polyline points={coords('recebidos')} fill="none" stroke="#8fb99f" strokeWidth="2" strokeDasharray="6 5" />{[0, 1, 2, 3].map((x) => <line key={x} x1="0" x2="800" y1={30 + x * 48} y2={30 + x * 48} stroke="#e7ede8" />)}</svg><div className="nossa-grafico-meses">{valores.map((x) => <span key={x.rotulo}>{x.rotulo}</span>)}</div><div className="nossa-grafico-legenda"><span><i /> Emitidos · {aoa(valores.reduce((s, x) => s + x.emitidos, 0), { casas: false })}</span><span><i /> Recebidos · {aoa(valores.reduce((s, x) => s + x.recebidos, 0), { casas: false })}</span></div></div>
}

export function VisaoGeral() {
  const c = useCarteira()
  return (
    <div className="pilha-g dashboard dashboard-nossa">
      <Conteudo pedido={c}>
        {(d) => {
          const ind = calcularIndicadores(d)
          const g = (k: string) => ind.find((x) => x.chave === k)!
          const estados = Object.entries(d.painel.apolicesPorEstado)
          const qualidade = qualidadePorEstacao(d.explicacoes)
          return (
            <>
              <div className="dashboard-filters" aria-label="Filtros do painel"><span><Icone nome="documento" tamanho={15} /> Campanha <strong>2026 / 2027</strong></span><span><Icone nome="mapa" tamanho={15} /> Região <strong>Todas</strong></span><span><Icone nome="planta" tamanho={15} /> Cultura <strong>Todas</strong></span><span><Icone nome="parametros" tamanho={15} /> Mais filtros</span></div>
              <section className="destaques dashboard-metrics" aria-label="Indicadores principais">
                {(['agricultores', 'fazendas', 'activas', 'premiosRecebidos', 'calculadas', 'casos'] as const).map((k) => (
                  <Link key={k} to={g(k).lista ?? '#'} className="destaque"><span className="nossa-destaque-topo"><span className="nossa-destaque-icone"><Icone nome={ICONES_INDICADOR[k]} tamanho={18} /></span><span className="destaque-nome">{g(k).nome}</span><Icone nome="avancar" tamanho={14} /></span><span className="destaque-valor"><ValorIndicador i={g(k)} /></span></Link>
                ))}
              </section>
              <div className="duas-colunas dashboard-panels nossa-grafico-paineis">
                <section className="bloco dashboard-panel nossa-evolucao" aria-labelledby="t-evolucao"><div className="nossa-tabela-cabeca"><div><p className="pagina-kicker">EVOLUÇÃO DA CARTEIRA</p><h2 id="t-evolucao">Prémios emitidos e recebidos</h2></div><select aria-label="Período do gráfico" defaultValue="6"><option value="6">Últimos 6 meses</option></select></div><GraficoPremios carteira={d} /></section>
                <section className="bloco dashboard-panel dashboard-distribution" aria-labelledby="t-prov"><div className="linha entre"><div><p className="dashboard-kicker">DISTRIBUIÇÃO</p><h2 id="t-prov">Carteira por província</h2></div><Link to="/nossa/provincias">Explorar mapa</Link></div><MapaCarteira fazendas={d.fazendas} /><BarrasProvincia linhas={porProvincia(d)} /></section>
              </div>
              <div className="duas-colunas dashboard-panels">
                <section className="bloco dashboard-panel" aria-labelledby="t-carteira">
                  <h2 id="t-carteira">Carteira</h2>
                  <table className="tabela tabela-indicadores"><tbody>{['agricultores', 'fazendas', 'activas', 'capital', 'premiosEmitidos', 'premiosRecebidos'].map((k) => <LinhaIndicador key={k} i={g(k)} />)}</tbody></table>
                </section>
                <section className="bloco dashboard-panel" aria-labelledby="t-ind">
                  <h2 id="t-ind">Indemnizações</h2>
                  <table className="tabela tabela-indicadores"><tbody>{['calculadas', 'autorizadas', 'pagas', 'sinistralidade', 'taxa', 'casos'].map((k) => <LinhaIndicador key={k} i={g(k)} />)}</tbody></table>
                  {!d.comAutorizacao && <p className="pequeno secundario">O servidor ainda não separa “autorizado”: mostramos calculado e pago.</p>}
                </section>
              </div>
              <section className="bloco dashboard-panel" aria-labelledby="t-estados">
                <h2 id="t-estados">Apólices por estado</h2>
                <table className="tabela"><thead><tr><th scope="col">Estado</th><th scope="col" className="num">Apólices</th></tr></thead>
                  <tbody>{estados.length === 0 ? <tr><td colSpan={2} className="secundario">Sem apólices. Carregue um cenário na consola demo.</td></tr> : estados.map(([e, n]) => <tr key={e}><td><Link to={`/nossa/apolices?estado=${e}`}>{e === 'AguardaPagamento' ? 'A aguardar pagamento' : e}</Link></td><td className="num">{n}</td></tr>)}</tbody></table>
              </section>
              <section className="bloco dashboard-panel" aria-labelledby="t-qual">
                <h2 id="t-qual">Qualidade dos dados por estação</h2>
                <table className="tabela"><thead><tr><th scope="col">Estação</th><th scope="col">Última leitura</th><th scope="col" className="num">Dias com dados</th><th scope="col" className="num">Janelas suspensas</th></tr></thead>
                  <tbody>{qualidade.length === 0 ? <tr><td colSpan={4} className="secundario">Sem apólices em vigor.</td></tr> : qualidade.map((q) => <tr key={q.estacaoId}><td>{q.nome}</td><td>{q.ultimaLeitura ? data(q.ultimaLeitura) : 'nenhuma'}</td><td className="num">{q.diasComDados} de {q.diasJanela}{q.diasJanela ? ` (${percentagem(q.diasComDados / q.diasJanela)})` : ''}</td><td className="num">{q.janelasBloqueadas ? <span className="aviso-texto"><Icone nome="pausa" tamanho={16} /> {q.janelasBloqueadas}</span> : 0}</td></tr>)}</tbody></table>
                <p className="pequeno"><Link to="/nossa/clima">Ver clima e dados</Link></p>
              </section>
            </>
          )
        }}
      </Conteudo>
    </div>
  )
}
