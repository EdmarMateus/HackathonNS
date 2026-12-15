import { Link } from 'react-router'
import { Carregando, Erro } from '../../componentes/Estados'
import { Icone } from '../../componentes/Icone'
import { BadgeApolice } from '../../componentes/EstadoBadge'
import { MensagemSimples, ValorMonetario } from '../../componentes/Texto'
import { aoa, data, dataHora } from '../../dominio/formato'
import type { Apolice, Explicacao } from '../../api/tipos'
import { useAgricultor } from './contexto'
import { useExplicacao } from './comum'

function fraseCobertura(a: Apolice | null, e: Explicacao | undefined) {
  if (!a) return 'Ainda não tem seguro para esta campanha.'
  if (a.estado === 'Recusada') return `O pedido ${a.numero} foi recusado. Pode tentar com outra cultura ou falar com o apoio.`
  if (a.estado === 'AguardaPagamento') return 'Aceitou o seguro, mas a cobertura só começa depois de pagar o prémio.'
  const d = e?.decisao
  if (!d) return 'O seu seguro está activo.'
  if (d.estado === 'ComIndemnizacao') {
    const i = d.indemnizacao
    return i?.estado === 'PagaSimulada' ? `Enviámos ${aoa(d.valor ?? 0)} (pagamento simulado).` : i?.estado === 'Autorizada' ? 'A indemnização foi autorizada. Ainda não foi paga.' : 'Choveu pouco: calculámos uma indemnização. Falta a NOSSA autorizar.'
  }
  if (d.estado === 'SemIndemnizacao') return 'Choveu o suficiente nesta campanha: o seguro não paga. A sua cultura teve a água que precisava.'
  if (d.estado === 'Suspensa') return 'Faltam leituras de chuva da estação. A decisão está suspensa: não é zero, fica por decidir.'
  return 'O seu milho está protegido. Estamos a medir a chuva todos os dias.'
}

export function Inicio() {
  const { pedido, apoliceActual: a, fazendaDe, ultimaNotificacao } = useAgricultor()
  const exp = useExplicacao(a && (a.estado === 'Activa' || a.estado === 'Encerrada') ? a.id : null)
  if (pedido.erro && !pedido.dados) return <Erro mensagem={pedido.erro} onRepetir={pedido.recarregar} />
  if (!pedido.dados) return <Carregando />
  const d = pedido.dados
  const primeiroNome = d.agricultor.nome.replace('[DEMO] ', '').split(/[ ·]/)[0]
  const e = exp.dados
  const ind = e?.decisao.indemnizacao
  const leituras = (e?.fases.flatMap((f) => f.leituras) ?? []).slice(-12)
  const totalChuva = leituras.reduce((soma, l) => soma + l.milimetros, 0)
  const estadoSeguro = a?.estado === 'Activa' ? 'Apólice activa' : a?.estado === 'AguardaPagamento' ? 'A aguardar pagamento' : a?.estado === 'Recusada' ? 'Pedido recusado' : 'Sem apólice activa'

  // Uma tarefa principal por ecrã.
  const tarefa = d.fazendas.length === 0 ? { texto: 'Registe a sua fazenda para poder simular o seguro.', botao: 'Registar fazenda', para: '/agricultor/fazendas' }
    : !a || a.estado === 'Recusada' ? { texto: 'Veja quanto custa proteger a sua lavra contra a falta de chuva.', botao: 'Simular seguro', para: '/agricultor/simular' }
      : a.estado === 'AguardaPagamento' ? { texto: `Falta pagar o prémio de ${aoa(a.premioTotal)}.`, botao: 'Pagar prémio', para: `/agricultor/pagar/${a.id}` }
        : ind && ind.valorCalculado > 0 ? { texto: 'Veja porque vai receber e em que passo está o pagamento.', botao: 'Ver quanto vou receber', para: '/agricultor/indemnizacoes' }
          : { texto: 'Veja quanto choveu na estação, dia a dia.', botao: 'Ver quanto choveu', para: '/agricultor/clima' }

  return (
    <div className="pilha-g dashboard dashboard-agricultor">
      <header className="pilha dashboard-hero dashboard-hero-agricultor">
        <div>
        <p className="dashboard-kicker">BOM DIA, {primeiroNome.toUpperCase()}</p>
        <h1>{a ? 'A sua fazenda está protegida.' : 'Proteja a sua fazenda.'}</h1>
        <p className="frase-estado">{fraseCobertura(a, e)}</p>
        {a && <p className="linha pequeno"><BadgeApolice estado={a.estado} /> <span className="secundario">Apólice {a.numero}{fazendaDe(a.parcelaId) ? ` · ${fazendaDe(a.parcelaId)!.nome}` : ''}</span></p>}
        </div>
        <div className="dashboard-hero-mark" aria-hidden="true"><Icone nome="chuva" tamanho={26} /><span>Estação INAMET</span><strong>{e?.estacao?.nome ?? 'Dados climáticos'}</strong></div>
      </header>

      <div className="dashboard-overview">
      <section className="tarefa dashboard-action" aria-labelledby="t-tarefa">
        <h2 id="t-tarefa" className="sr-only">O que fazer agora</h2>
        <p className="dashboard-kicker">PRÓXIMA ACÇÃO</p>
        <p>{tarefa.texto}</p>
        <Link to={tarefa.para} className="botao botao-grande">{tarefa.botao}</Link>
      </section>

      <section className="dashboard-status bloco" aria-label="Estado do seguro">
        <span className="dashboard-status-icon"><Icone nome="escudo" /></span>
        <span className="secundario">Estado do seguro</span>
        <strong>{estadoSeguro}</strong>
        <span className={`dashboard-pill ${a?.estado === 'Activa' ? 'activo' : ''}`}>{a?.estado === 'Activa' ? 'Protegido' : a?.estado === 'AguardaPagamento' ? 'Acção necessária' : 'Acompanhe o seu seguro'}</span>
      </section>
      </div>
      <div className="dashboard-metrics agricultor-metrics">
        <section className="bloco agricultor-metric"><span className="dashboard-status-icon chuva"><Icone nome="chuva" /></span><span className="secundario">Chuva acumulada</span><strong>{totalChuva} mm</strong><small>Últimos {leituras.length || 0} dias com dados</small></section>
        <section className="bloco agricultor-metric"><span className="dashboard-status-icon dinheiro"><Icone nome="moeda" /></span><span className="secundario">Indemnização</span><strong>{ind?.valorCalculado ? aoa(ind.valorCalculado) : '—'}</strong><small>{ind?.estadoNome ?? 'Sem valor calculado'}</small></section>
      </div>
      <div className="dashboard-lower">
      {
        <section aria-labelledby="t-pluvio" className="bloco dashboard-panel dashboard-rain-panel agricultor-rain">
          <header className="dashboard-section-heading"><div><p className="dashboard-kicker">CHUVA OBSERVADA</p><h2 id="t-pluvio">{leituras.length ? `${data(leituras[0].data)} — ${data(leituras[leituras.length - 1].data)}` : 'Acompanhamento da chuva'}</h2></div><Link to="/agricultor/clima">Ver detalhes <Icone nome="avancar" /></Link></header>
          <div className="agricultor-chart" role="img" aria-label={`Chuva acumulada: ${totalChuva} milímetros nos últimos ${leituras.length} dias`}>
            {leituras.map((l, i) => <span key={`${l.data}-${i}`} title={`${data(l.data)}: ${l.milimetros} mm`}><i style={{ height: `${Math.max(4, l.milimetros / Math.max(1, ...leituras.map((x) => x.milimetros)) * 100)}%` }} /><small>{i + 1}</small></span>)}
            {!leituras.length && <p className="secundario">Ainda não há leituras para apresentar.</p>}
          </div>
          <p className="agricultor-rain-source"><Icone nome="certo" tamanho={15} /> Fonte: {e?.estacao?.nome ?? 'estação INAMET'} · {leituras.length ? `Última leitura ${data(leituras[leituras.length - 1].data)}` : 'Aguardando dados observados'}</p>
        </section>
      }
      {a?.estado === 'Activa' && exp.aCarregar && !e && <Carregando texto="A ler a chuva da estação…" />}

      {ind && ind.valorCalculado > 0 && (
        <MensagemSimples icone="moeda" tom={ind.estado === 'PagaSimulada' ? 'folha' : 'milho'}>
          <p><strong>Indemnização: </strong><ValorMonetario valor={ind.valorCalculado} qualificador={ind.estado === 'PagaSimulada' ? 'pago' : ind.estado === 'Autorizada' ? 'autorizado' : 'calculado'} /></p>
        </MensagemSimples>
      )}

      <aside className="bloco agricultor-quick" aria-labelledby="t-acesso-rapido"><h2 id="t-acesso-rapido">Acesso rápido</h2><div className="agricultor-quick-grid">
        <Link to="/agricultor/simular"><Icone nome="grafico" /><strong>Simular seguro</strong></Link>
        <Link to="/agricultor/clima"><Icone nome="chuva" /><strong>Consultar clima</strong></Link>
        <Link to="/agricultor/problema"><Icone nome="mensagem" /><strong>Reportar problema</strong></Link>
        <Link to="/agricultor/ajuda"><Icone nome="ajuda" /><strong>Pedir ajuda</strong></Link>
      </div></aside>
      </div>
      <div className="duas-colunas">
        <section aria-labelledby="t-aviso" className="bloco dashboard-panel">
          <h2 id="t-aviso">Último aviso</h2>
          {ultimaNotificacao ? <><p className="pequeno secundario">{dataHora(ultimaNotificacao.criadaEm)}</p><p><strong>{ultimaNotificacao.titulo}</strong></p><p>{ultimaNotificacao.mensagem}</p><Link to="/agricultor/avisos">Ver todos os avisos</Link></> : <p className="secundario">Sem avisos.</p>}
        </section>
        <section aria-labelledby="t-cobranca" className="bloco dashboard-panel">
          <h2 id="t-cobranca">Próxima cobrança</h2>
          {a?.estado === 'AguardaPagamento' ? <p>Prémio único de <ValorMonetario valor={a.premioTotal} />, por pagar.</p> : <p className="secundario">Nenhuma. O prémio é pago uma vez por campanha{a?.dataActivacao ? ` (pago a ${data(a.dataActivacao)})` : ''}.</p>}
        </section>
      </div>
      <p><Link to="/agricultor/problema"><Icone nome="mensagem" tamanho={18} /> Algo não está certo? Comunicar problema</Link></p>
    </div>
  )
}
