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
  return (
    <div className="pilha-g apolices-lista-pagina">
      <header className="pagina-topo">
        <div>
          <p className="secundario">Contratos e documentos</p>
        </div>
        <Link className="botao" to="/agricultor/simular"><Icone nome="mais" /> Simular novo seguro</Link>
      </header>

      {lista.length === 0 ? <SemApolice texto="Ainda não tem nenhuma apólice." /> : (
        <ul className="lista-apolices">
          {lista.map((a) => (
            <li key={a.id}>
              <article className="bloco apolice-lista-cartao">
                <header className="apolice-cabeca">
                  <div><p className="pagina-kicker">APÓLICE {a.numero}</p><h2>Seguro agrícola paramétrico</h2><p className="secundario">{fazendaDe(a.parcelaId)?.nome ?? 'Fazenda'} · {parcelaDe(a.parcelaId)?.culturaNome ?? 'Cultura'} · {numero(parcelaDe(a.parcelaId)?.areaHectares ?? 0)} ha</p></div>
                  <BadgeApolice estado={a.estado} />
                </header>
                <dl className="apolice-indicadores">
                  <div><dt>Capital seguro</dt><dd>{aoa(a.capital, { casas: false })}</dd></div>
                  <div><dt>Prémio</dt><dd>{aoa(a.premioTotal, { casas: false })}</dd></div>
                  <div><dt>Adesão</dt><dd>{data(a.dataAdesao)}</dd></div>
                  <div><dt>Sementeira</dt><dd>{data(a.dataSementeira)}</dd></div>
                </dl>
                <ol className="apolice-progresso" aria-label={`Estado da apólice ${a.numero}`}>
                  <li className={a.estado === 'Cotada' ? '' : a.estado === 'Recusada' ? 'recusada' : 'concluida'}><span>{a.estado === 'Recusada' ? <Icone nome="cruz" tamanho={16} /> : a.estado === 'Cotada' ? '1' : <Icone nome="certo" tamanho={16} />}</span><strong>{a.estado === 'Recusada' ? 'Proposta recusada' : a.estado === 'Cotada' ? 'Proposta criada' : 'Proposta aceite'}</strong><small>{data(a.dataAdesao)}</small></li>
                  <li className={a.estado === 'Activa' || a.estado === 'Encerrada' ? 'concluida' : ''}><span>{a.estado === 'Activa' || a.estado === 'Encerrada' ? <Icone nome="certo" tamanho={16} /> : '2'}</span><strong>Prémio confirmado</strong><small>{a.dataActivacao ? data(a.dataActivacao) : a.estado === 'Recusada' ? 'Não devido' : 'Pendente'}</small></li>
                  <li className={a.estado === 'Activa' || a.estado === 'Encerrada' ? 'concluida' : ''}><span>{a.estado === 'Activa' || a.estado === 'Encerrada' ? <Icone nome="certo" tamanho={16} /> : '3'}</span><strong>Cobertura</strong><small>{a.estado === 'Activa' ? 'Activa' : a.estado === 'Encerrada' ? 'Encerrada' : 'A aguardar'}</small></li>
                </ol>
                {a.motivoRecusa && <p className="aviso-texto">{a.motivoRecusa}</p>}
                <div className="apolice-accoes">
                  <Link className="botao" to={`/agricultor/apolices/${a.id}`}>Ver apólice <Icone nome="avancar" /></Link>
                  {a.estado === 'AguardaPagamento' && <Link className="botao botao-sec" to={`/agricultor/pagar/${a.id}`}>Pagar prémio</Link>}
                </div>
              </article>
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
  const { apolice: a, produto, fases, decisao, estacao, premio, fontes, linhaTempo } = exp.dados
  const parcela = parcelaDe(a.parcelaId)
  const fazenda = fazendaDe(a.parcelaId)
  const vigenciaInicio = fases[0]?.dataInicio
  const vigenciaFim = fases[fases.length - 1]?.dataFim
  const limite = fases[0] ? `${mm(fases[0].gatilhoMm)} / ${fases[0].diasJanela} dias` : 'Por definir'
  const propostaRecusada = a.estado === 'Recusada'
  const propostaAceite = a.estado !== 'Cotada' && !propostaRecusada
  const premioConfirmado = !!a.dataActivacao || a.estado === 'Activa' || a.estado === 'Encerrada'
  const coberturaActiva = a.estado === 'Activa' || a.estado === 'Encerrada'

  function abrirCondicoes() {
    const detalhes = document.getElementById('apolice-detalhes') as HTMLDetailsElement | null
    if (!detalhes) return
    detalhes.open = true
    detalhes.scrollIntoView({ behavior: 'smooth', block: 'start' })
  }

  return (
    <div className="pilha-g apolice-detalhe-pagina">
      <p><Link to="/agricultor/apolices"><Icone nome="voltar" tamanho={16} /> Todas as apólices</Link></p>
      <section className="bloco apolice-cartao-principal" aria-labelledby="titulo-apolice">
        <header className="apolice-cabeca">
          <div><p className="pagina-kicker">APÓLICE {a.numero}</p><h2 id="titulo-apolice">{produto?.nome ?? 'Seguro agrícola paramétrico'}</h2><p className="secundario">{fazenda?.nome ?? 'Fazenda'} · {parcela?.culturaNome ?? 'Cultura'} · {numero(parcela?.areaHectares ?? 0)} ha</p></div>
          <BadgeApolice estado={a.estado} />
        </header>
        <dl className="apolice-indicadores">
          <div><dt>Capital seguro</dt><dd>{aoa(a.capital, { casas: false })}</dd></div>
          <div><dt>Prémio</dt><dd>{aoa(a.premioTotal, { casas: false })}</dd></div>
          <div><dt>Vigência</dt><dd>{vigenciaInicio && vigenciaFim ? `${data(vigenciaInicio)} — ${data(vigenciaFim)}` : `Desde ${data(a.dataSementeira)}`}</dd></div>
          <div><dt>Limite</dt><dd>{limite}</dd></div>
        </dl>
        <ol className="apolice-progresso" aria-label="Estado da apólice">
          <li className={propostaRecusada ? 'recusada' : propostaAceite ? 'concluida' : ''}><span>{propostaRecusada ? <Icone nome="cruz" tamanho={16} /> : propostaAceite ? <Icone nome="certo" tamanho={16} /> : '1'}</span><strong>{propostaRecusada ? 'Proposta recusada' : propostaAceite ? 'Proposta aceite' : 'Proposta criada'}</strong><small>{data(a.dataAdesao)}</small></li>
          <li className={premioConfirmado ? 'concluida' : ''}><span>{premioConfirmado ? <Icone nome="certo" tamanho={16} /> : '2'}</span><strong>Prémio confirmado</strong><small>{propostaRecusada ? 'Não devido' : premioConfirmado ? a.dataActivacao ? data(a.dataActivacao) : 'Confirmado' : a.estado === 'Cotada' ? 'A aguardar proposta' : 'Pendente'}</small></li>
          <li className={coberturaActiva ? 'concluida' : ''}><span>{coberturaActiva ? <Icone nome="certo" tamanho={16} /> : '3'}</span><strong>Cobertura</strong><small>{coberturaActiva ? a.estado === 'Encerrada' ? 'Encerrada' : 'Activa' : propostaRecusada ? 'Não activa' : a.estado === 'Cotada' ? 'Ainda não contratada' : 'A aguardar pagamento'}</small></li>
        </ol>
        <div className="apolice-accoes">
          <button className="botao" onClick={() => window.print()}><Icone nome="documento" /> Documento digital</button>
          <button className="botao botao-sec" onClick={abrirCondicoes}><Icone nome="escudo" /> Condições</button>
          {a.estado === 'AguardaPagamento' && <Link className="botao botao-pagar-apolice" to={`/agricultor/pagar/${a.id}`}>Pagar prémio</Link>}
        </div>
      </section>

      <details id="apolice-detalhes" className="apolice-detalhes">
        <summary>Ver cobertura, cálculos e documentos</summary>
        <div className="apolice-detalhes-corpo">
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
      </details>
    </div>
  )
}
