import { Link } from 'react-router'
import { Conteudo } from '../../componentes/Estados'
import { Icone } from '../../componentes/Icone'
import { BarrasProvincia } from './Carteira'
import { calcularIndicadores, porProvincia, qualidadePorEstacao, type Indicador } from '../../dominio/indicadores'
import { aoa, data, percentagem } from '../../dominio/formato'
import { useCarteira } from './useCarteira'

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
                  <Link key={k} to={g(k).lista ?? '#'} className="destaque"><span className="destaque-nome">{g(k).nome}</span><span className="destaque-valor"><ValorIndicador i={g(k)} /></span></Link>
                ))}
              </section>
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
              <section className="bloco dashboard-panel dashboard-distribution" aria-labelledby="t-prov"><div className="linha entre"><div><p className="dashboard-kicker">DISTRIBUIÇÃO</p><h2 id="t-prov">Carteira por província</h2></div><Link to="/nossa/provincias">Explorar mapa</Link></div><BarrasProvincia linhas={porProvincia(d)} /></section>
            </>
          )
        }}
      </Conteudo>
    </div>
  )
}
