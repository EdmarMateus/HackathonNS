import { Link, useParams } from 'react-router'
import { Carregando, Erro } from '../../componentes/Estados'
import { BadgeApolice, BadgeDecisao, BadgeFase } from '../../componentes/EstadoBadge'
import { LinhaDoTempo } from '../../componentes/LinhaDoTempo'
import { AvisoRiscoBase, Formula, MensagemSimples, ValorMonetario } from '../../componentes/Texto'
import { Icone } from '../../componentes/Icone'
import { aoa, data, mm, numero, percentagem } from '../../dominio/formato'
import { useAgricultor } from './contexto'
import { SemApolice, useExplicacao } from './comum'

export function Apolices() {
  const { pedido, parcelaDe, fazendaDe } = useAgricultor()
  if (pedido.erro && !pedido.dados) return <Erro mensagem={pedido.erro} onRepetir={pedido.recarregar} />
  if (!pedido.dados) return <Carregando />
  const lista = [...pedido.dados.apolices].sort((a, b) => b.dataAdesao.localeCompare(a.dataAdesao))
  const activas = lista.filter((a) => a.estado === 'Activa').length
  const porPagar = lista.filter((a) => a.estado === 'AguardaPagamento').length
  return (
    <div className="pilha-g">
      <header className="pagina-topo">
        <div>
          <p className="pagina-kicker">O MEU SEGURO</p>
          <h1>As minhas apólices</h1>
          <p className="secundario">Veja o estado de cada pedido e entre para os detalhes da apólice.</p>
        </div>
        <Link className="botao" to="/agricultor/simular"><Icone nome="mais" /> Simular novo seguro</Link>
      </header>

      {lista.length > 0 && <div className="pagina-resumo" aria-label="Resumo">
        <section className="bloco resumo-cartao"><span className="icone-caixa"><Icone nome="escudo" /></span><span className="secundario">Apólices</span><strong>{lista.length}</strong></section>
        <section className="bloco resumo-cartao"><span className="icone-caixa chuva"><Icone nome="certo" /></span><span className="secundario">Activas</span><strong>{activas}</strong></section>
        <section className="bloco resumo-cartao"><span className="icone-caixa milho"><Icone nome="relogio" /></span><span className="secundario">Aguardam pagamento</span><strong>{porPagar}</strong></section>
      </div>}

      {lista.length === 0 ? <SemApolice texto="Ainda não tem nenhuma apólice." /> : (
        <ul className="lista-cartoes">
          {lista.map((a) => (
            <li key={a.id}>
              <Link to={`/agricultor/apolices/${a.id}`} className="item-lista">
                <span className="pilha">
                  <span className="linha"><strong>Apólice {a.numero}</strong><BadgeApolice estado={a.estado} /></span>
                  <span className="secundario">{parcelaDe(a.parcelaId)?.nome ?? 'Parcela'} · {fazendaDe(a.parcelaId)?.nome ?? ''} · semeado a {data(a.dataSementeira)}</span>
                  <span>Valor seguro <span className="valor">{aoa(a.capital)}</span> · prémio <span className="valor">{aoa(a.premioTotal)}</span></span>
                  {a.motivoRecusa && <span className="aviso-texto">{a.motivoRecusa}</span>}
                </span>
                <Icone nome="avancar" />
              </Link>
            </li>
          ))}
        </ul>
      )}
    </div>
  )
}

export function ApoliceDetalhe() {
  const { id = '' } = useParams()
  const { pedido, parcelaDe, fazendaDe } = useAgricultor()
  const exp = useExplicacao(id)
  if (exp.erro && !exp.dados) return <Erro mensagem={exp.erro} onRepetir={exp.recarregar} />
  if (!exp.dados || !pedido.dados) return <Carregando />
  const { apolice: a, fases, decisao, estacao, premio, fontes, linhaTempo } = exp.dados
  const parcela = parcelaDe(a.parcelaId)
  const fazenda = fazendaDe(a.parcelaId)

  return (
    <div className="pilha-g">
      <p><Link to="/agricultor/apolices"><Icone nome="voltar" tamanho={16} /> Todas as apólices</Link></p>
      <header className="pilha">
        <h1>Apólice {a.numero}</h1>
        <p className="linha"><BadgeApolice estado={a.estado} /><BadgeDecisao estado={decisao.estado} /></p>
        <MensagemSimples icone={decisao.estado === 'ComIndemnizacao' ? 'moeda' : 'info'} tom={decisao.estado === 'Recusada' || decisao.estado === 'Suspensa' ? 'laterite' : 'chuva'}><p><strong>{decisao.titulo}.</strong> {decisao.mensagem}</p></MensagemSimples>
      </header>
      {a.estado === 'AguardaPagamento' && <Link className="botao botao-grande" to={`/agricultor/pagar/${a.id}`}>Pagar prémio</Link>}

      <section className="bloco" aria-labelledby="t-partes">
        <h2 id="t-partes">Partes e valores</h2>
        <dl className="resumo">
          <div><dt>Segurado</dt><dd>{pedido.dados.agricultor.nome}</dd></div>
          <div><dt>Seguradora</dt><dd>NOSSA Seguros</dd></div>
          <div><dt>Parcela</dt><dd>{parcela?.nome} · {parcela?.culturaNome} · {numero(parcela?.areaHectares ?? 0)} ha</dd></div>
          <div><dt>Fazenda</dt><dd>{fazenda?.nome} · {fazenda?.localizacao.municipio}, {fazenda?.localizacao.provinciaNome}</dd></div>
          <div><dt>Valor seguro (máximo a receber)</dt><dd className="valor">{aoa(a.capital)}</dd></div>
          <div><dt>Prémio</dt><dd className="valor">{aoa(a.premioTotal)}{a.dataActivacao ? ` · pago a ${data(a.dataActivacao)} (simulação)` : ' · por pagar'}</dd></div>
          <div><dt>Vigência</dt><dd>{fases.length ? `${data(fases[0].dataInicio)} a ${data(fases[fases.length - 1].dataFim)}` : `a partir de ${data(a.dataSementeira)}`}</dd></div>
          <div><dt>Fonte da chuva</dt><dd>{estacao ? `${estacao.nome} (${estacao.provinciaNome})` : 'Sem estação'}</dd></div>
        </dl>
      </section>

      {fases.length > 0 && (
        <section className="bloco" aria-labelledby="t-fases">
          <h2 id="t-fases">Fases e janelas</h2>
          <div className="tabela-rolar" role="region" aria-label="Fases da apólice" tabIndex={0}>
            <table className="tabela">
              <thead><tr><th scope="col">Fase</th><th scope="col">Janela</th><th scope="col" className="num">Choveu</th><th scope="col" className="num">Começa a pagar abaixo de</th><th scope="col" className="num">Dias com dados</th><th scope="col">Estado</th><th scope="col" className="num">Valor</th></tr></thead>
              <tbody>{fases.map((f) => (
                <tr key={f.faseId}><td>{f.nome}</td><td>{data(f.dataInicio)} a {data(f.dataFim)}</td><td className="num">{f.diasComDados ? mm(f.acumuladoMm) : 'sem dados'}</td><td className="num">{mm(f.gatilhoMm)}</td><td className="num">{f.diasComDados}/{f.diasJanela}</td><td><BadgeFase estado={f.estado} /></td><td className="num">{f.valorCalculado != null ? aoa(f.valorCalculado) : f.estado === 'SuspensaDadosInsuficientes' ? 'por decidir' : `até ${aoa(f.valorMaximo)}`}</td></tr>
              ))}</tbody>
            </table>
          </div>
          <p className="secundario pequeno">Peso de cada fase: {fases.map((f) => `${f.nome} ${percentagem(f.pesoCapital)}`).join(' · ')}.</p>
        </section>
      )}

      {premio && <section className="bloco"><Formula titulo="Como foi calculado o prémio" passos={premio.passos} /></section>}
      {decisao.passos.length > 0 && <section className="bloco"><Formula titulo="Como chegámos à decisão" formula="Valor da fase = capital × peso × severidade; severidade = (gatilho − chuva) ÷ (gatilho − saída)" passos={decisao.passos} />{decisao.valor != null && decisao.valor > 0 && <p>Resultado: <ValorMonetario valor={decisao.valor} qualificador={decisao.indemnizacao?.estado === 'PagaSimulada' ? 'pago' : decisao.indemnizacao?.estado === 'Autorizada' ? 'autorizado' : 'calculado'} /></p>}</section>}

      <section className="bloco" aria-labelledby="t-fontes">
        <h2 id="t-fontes">De onde vêm os dados</h2>
        <ul className="lista-simples">{fontes.map((f) => <li key={f.fonte}><strong>{f.fonte}</strong> · {f.papel}: {f.descricao}</li>)}</ul>
      </section>
      {estacao && <AvisoRiscoBase texto={`Este seguro paga conforme a chuva medida na estação ${estacao.nome}, e não a chuva que cai exactamente na sua lavra. Por isso pode ter perdas e não receber, ou receber sem ter perdas.`} />}

      <section className="bloco" aria-labelledby="t-doc">
        <h2 id="t-doc">Documentos</h2>
        <p className="secundario">As condições desta apólice estão nesta página. Pode imprimir ou guardar em PDF.</p>
        <button className="botao botao-sec" onClick={() => window.print()}><Icone nome="documento" /> Imprimir condições</button>
      </section>

      <section className="bloco" aria-labelledby="t-lt">
        <h2 id="t-lt">Linha do tempo</h2>
        <LinhaDoTempo itens={linhaTempo} />
      </section>
    </div>
  )
}
