import { useState } from 'react'
import { api, ApiErro } from '../../api'
import type { Caso, Notificacao } from '../../api/tipos'
import { Seleccao } from '../../componentes/Campo'
import { Carregando, Conteudo, Erro, NaoDisponivel } from '../../componentes/Estados'
import { BadgeCaso } from '../../componentes/EstadoBadge'
import { Definicao, Equivalencia } from '../../componentes/Texto'
import { Icone } from '../../componentes/Icone'
import { usePedido } from '../../hooks/usePedido'
import { dadosMudaram, mostrarToast } from '../../estado/dados'
import { dataHora } from '../../dominio/formato'
import { useAgricultor } from './contexto'

const MOTIVOS = ['Choveu pouco na minha lavra, mas o seguro diz que choveu o suficiente', 'O valor está errado', 'Ainda não recebi o pagamento', 'Quero mudar os meus dados', 'Outro assunto']

/** Comunicar problema e acompanhar pedido (casos), com protocolo e mensagens visíveis. */
export function Problema() {
  const { pedido, apoliceActual } = useAgricultor()
  const agricultorId = pedido.dados?.agricultor.id
  const casos = usePedido<Caso[]>(agricultorId ? (signal) => api.casos({ agricultorId }, { signal }) : null, [agricultorId])
  const [f, setF] = useState({ motivo: MOTIVOS[0], descricao: '' })
  const [erro, setErro] = useState('')
  const [aEnviar, setAEnviar] = useState(false)
  const [resposta, setResposta] = useState<Record<string, string>>({})

  if (!api.disponivel('casos')) return <div className="pilha-g"><h1>Comunicar problema</h1><NaoDisponivel funcao="O registo de pedidos (casos)" /></div>

  async function enviar(e: React.FormEvent) {
    e.preventDefault()
    if (!f.descricao.trim()) { setErro('Conte em poucas palavras o que aconteceu.'); return }
    setAEnviar(true); setErro('')
    try {
      const c = await api.criarCaso({ agricultorId: agricultorId!, apoliceId: apoliceActual?.id ?? null, tipo: 'ReclamacaoAgricultor', titulo: f.motivo, descricao: f.descricao.trim() })
      setF({ ...f, descricao: '' }); dadosMudaram()
      mostrarToast({ titulo: `Pedido ${c.protocolo} enviado`, texto: 'Guarde este número para acompanhar.', tom: 'folha' })
    } catch (x) { setErro(x instanceof ApiErro ? x.message : 'Não foi possível enviar. O texto continua aqui; tente de novo.') } finally { setAEnviar(false) }
  }
  async function responder(c: Caso) {
    const t = resposta[c.id]?.trim()
    if (!t) return
    try { await api.mensagemCaso(c.id, t, 'Agricultor', true); setResposta({ ...resposta, [c.id]: '' }); dadosMudaram() } catch (x) { mostrarToast({ titulo: 'Mensagem não enviada', texto: x instanceof ApiErro ? x.message : '', tom: 'laterite' }) }
  }

  return (
    <div className="pilha-g">
      <h1>Comunicar problema</h1>
      <form className="bloco pilha form" onSubmit={enviar} noValidate>
        <h2>Novo pedido</h2>
        <Seleccao rotulo="O que se passa?" valor={f.motivo} onMudar={(v) => setF({ ...f, motivo: v })} opcoes={MOTIVOS.map((m) => ({ valor: m, nome: m }))} />
        <div className="campo"><label htmlFor="desc">Conte o que aconteceu</label><div className="campo-caixa"><textarea id="desc" rows={4} value={f.descricao} onChange={(e) => setF({ ...f, descricao: e.target.value })} aria-describedby="desc-a" /></div><p id="desc-a" className="campo-ajuda">{apoliceActual ? `Fica ligado à apólice ${apoliceActual.numero}.` : 'Sem apólice ligada.'} Respondemos em até 2 dias úteis.</p></div>
        {erro && <p className="erro-texto" role="alert">{erro}</p>}
        <button className="botao" disabled={aEnviar}>{aEnviar ? 'A enviar…' : 'Enviar pedido'}</button>
      </form>
      <section className="pilha" aria-labelledby="t-pedidos">
        <h2 id="t-pedidos">Os meus pedidos</h2>
        <Conteudo pedido={casos} vazio={(l) => (l.length === 0 ? <p className="secundario">Ainda não fez nenhum pedido.</p> : null)}>
          {(l) => l.map((c) => (
            <article key={c.id} className="bloco pilha">
              <div className="linha entre"><h3>Pedido {c.protocolo}</h3><BadgeCaso estado={c.estado} /></div>
              <p><strong>{c.titulo}</strong>{c.numeroApolice ? <span className="secundario"> · apólice {c.numeroApolice}</span> : null}</p>
              {c.decisao && <p className="decisao-caso"><Icone nome="balanca" tamanho={18} /> <strong>Decisão: {c.decisao.nome}.</strong> {c.decisao.motivo}</p>}
              <ol className="mensagens">{c.mensagens.filter((m) => m.visivelAgricultor).map((m) => <li key={m.id} className={`msg-${m.autor}`}><p className="pequeno secundario">{m.autor === 'Agricultor' ? 'Você' : m.nome} · {dataHora(m.quando)}</p><p>{m.texto}</p></li>)}</ol>
              {c.estado !== 'Fechado' && <div className="linha"><label className="sr-only" htmlFor={`r-${c.id}`}>Responder</label><input id={`r-${c.id}`} className="entrada-texto" placeholder="Escrever uma resposta" value={resposta[c.id] ?? ''} onChange={(e) => setResposta({ ...resposta, [c.id]: e.target.value })} /><button className="botao botao-sec" onClick={() => responder(c)}>Enviar</button></div>}
            </article>
          ))}
        </Conteudo>
      </section>
    </div>
  )
}

export function Avisos() {
  const { pedido } = useAgricultor()
  const id = pedido.dados?.agricultor.id
  const lista = usePedido<Notificacao[]>(id ? (signal) => api.notificacoes(id, undefined, { signal }) : null, [id])
  async function lida(n: Notificacao) { try { await api.marcarLida(n.id); lista.recarregar() } catch { /* fica por ler */ } }
  return (
    <div className="pilha-g">
      <h1>Avisos</h1>
      <Conteudo pedido={lista} vazio={(l) => (l.length === 0 ? <p className="secundario">Sem avisos. Quando chover na estação ou houver uma decisão, avisamos aqui.</p> : null)}>
        {(l) => (
          <ul className="lista-avisos">
            {[...l].sort((a, b) => b.criadaEm.localeCompare(a.criadaEm)).map((n) => (
              <li key={n.id} className={n.lida ? 'lida' : 'nova'}>
                <p className="linha entre"><strong>{!n.lida && <span className="ponto-novo">Novo · </span>}{n.titulo}</strong><span className="pequeno secundario">{dataHora(n.criadaEm)}</span></p>
                <p>{n.mensagem}</p>
                {!n.lida && <button className="botao-texto" onClick={() => lida(n)}>Marcar como lido</button>}
              </li>
            ))}
          </ul>
        )}
      </Conteudo>
    </div>
  )
}

export function PedidosVisitas() {
  const { pedido } = useAgricultor()
  const agricultorId = pedido.dados?.agricultor.id
  const casos = usePedido<Caso[]>(agricultorId ? (signal) => api.casos({ agricultorId }, { signal }) : null, [agricultorId])
  if (!api.disponivel('casos')) return <div className="pilha-g"><h1>Pedidos e visitas</h1><NaoDisponivel funcao="O acompanhamento de pedidos" /></div>
  return (
    <div className="pilha-g pedidos-visitas">
      <header className="pagina-topo"><div><p className="pagina-kicker">ACOMPANHAMENTO</p><h1>Pedidos e visitas</h1><p className="secundario">Veja o andamento dos pedidos que enviou e as actualizações da equipa.</p></div></header>
      <Conteudo pedido={casos} vazio={(lista) => lista.length === 0 ? <div className="estado estado-vazio"><h2>Ainda não tem pedidos</h2><p>Quando comunicar um problema, poderá acompanhar aqui as respostas e os próximos passos.</p></div> : null}>
        {(lista) => <div className="pedidos-lista">{[...lista].sort((a, b) => b.criadoEm.localeCompare(a.criadoEm)).map((c) => {
          const mensagens = c.mensagens.filter((m) => m.visivelAgricultor)
          const ultima = mensagens.at(-1)
          return <article key={c.id} className="bloco pedido-visita-card">
            <header className="linha entre"><div><p className="pagina-kicker">PEDIDO {c.protocolo}</p><h2>{c.titulo}</h2></div><BadgeCaso estado={c.estado} /></header>
            <p className="secundario">Aberto {dataHora(c.criadoEm)}{c.numeroApolice ? ` · Apólice ${c.numeroApolice}` : ''}</p>
            <ol className="pedido-etapas" aria-label={`Estado do pedido ${c.protocolo}`}>
              <li className="feito"><span aria-hidden="true"><Icone nome="certo" /></span><div><strong>Pedido recebido</strong><small>O seu pedido está registado.</small></div></li>
              <li className={c.estado === 'Fechado' ? 'feito' : 'actual'}><span aria-hidden="true"><Icone nome={c.estado === 'Fechado' ? 'certo' : 'relogio'} /></span><div><strong>{c.estado === 'Fechado' ? 'Análise concluída' : 'Em análise'}</strong><small>{c.decisao?.motivo ?? 'A equipa está a acompanhar o caso.'}</small></div></li>
              <li className={ultima ? 'feito' : ''}><span aria-hidden="true"><Icone nome={ultima ? 'mensagem' : 'relogio'} /></span><div><strong>Actualização mais recente</strong><small>{ultima ? `${ultima.autor === 'Agricultor' ? 'A sua mensagem' : ultima.nome} · ${dataHora(ultima.quando)}: ${ultima.texto}` : 'Ainda não há uma actualização.'}</small></div></li>
            </ol>
            <p className="pedido-proximo"><strong>Próximo passo</strong><br />{c.estado === 'Fechado' ? 'Este pedido foi concluído. Se ainda precisar de ajuda, comunique um novo problema.' : 'Acompanhe as mensagens deste pedido. Se for necessária uma visita à lavra, a equipa combinará consigo.'}</p>
            <a className="botao botao-sec" href="/agricultor/problema">Abrir pedidos e responder</a>
          </article>
        })}</div>}
      </Conteudo>
    </div>
  )
}

export function Ajuda() {
  const { pedido } = useAgricultor()
  if (pedido.erro && !pedido.dados) return <Erro mensagem={pedido.erro} onRepetir={pedido.recarregar} />
  if (!pedido.dados) return <Carregando />
  const d = pedido.dados.agricultor

  return (
    <div className="pilha-g">
      <header className="pagina-topo">
        <div>
          <p className="pagina-kicker">APOIO E CONTA</p>
          <h1>Ajuda e conta</h1>
          <p className="secundario">Veja os seus dados, entenda as palavras do seguro e saiba como pedir apoio.</p>
        </div>
      </header>

      <div className="duas-colunas">
        <section className="bloco conta-cartao" aria-labelledby="t-conta">
          <h2 id="t-conta">A minha conta</h2>
          <dl className="resumo">
            <div className="conta-linha"><dt>Nome</dt><dd>{d.nome.replace('[DEMO] ', '')}</dd></div>
            <div className="conta-linha"><dt>NIF / BI</dt><dd>{d.nif}</dd></div>
            <div className="conta-linha"><dt>Telefone</dt><dd>{d.telefone || 'Não indicado'}</dd></div>
            <div className="conta-linha"><dt>E-mail</dt><dd>{d.email || 'Não indicado'}</dd></div>
          </dl>
          <p className="pequeno secundario">Para alterar dados sensíveis, fale com o apoio ou com o seu agente de campo.</p>
        </section>

        <section className="bloco conta-cartao" aria-labelledby="t-contacto">
          <h2 id="t-contacto">Falar com alguém</h2>
          <p>Se algo não está certo, pode comunicar o problema aqui na aplicação.</p>
          <p className="secundario">A NOSSA responde no espaço de pedidos. O número da linha de apoio é definido pela seguradora.</p>
          <div className="cartao-acoes">
            <a className="botao botao-sec" href="/agricultor/problema">Comunicar problema</a>
            <a className="botao-texto" href="/agricultor/avisos">Ver avisos</a>
          </div>
        </section>
      </div>

      <section className="pilha" aria-labelledby="t-gl">
        <h2 id="t-gl">Palavras do seguro</h2>
        <Definicao termo="mm de chuva (milímetros)"><p>A quantidade de chuva. 1 mm = 1 litro de água em cada metro quadrado de terra. 90 mm ≈ 9 baldes de 10 litros por metro quadrado.</p></Definicao>
        <Definicao termo="Gatilho (quando começa a pagar)"><p>A chuva mínima que a cultura precisa numa fase. Se chover menos do que isto, o seguro começa a pagar.</p></Definicao>
        <Definicao termo="Saída (quando paga o máximo)"><p>Se chover isto ou menos, foi seca grave: o seguro paga o máximo da fase.</p></Definicao>
        <Definicao termo="Fase"><p>Um período da vida da planta (estabelecimento, floração). Cada fase tem o seu gatilho e o seu valor máximo.</p></Definicao>
        <Definicao termo="Risco de base"><p>A chuva é medida na estação do INAMET, não na sua lavra. Pode chover de forma diferente na sua terra. Por isso pode ter perdas e não receber, ou receber sem ter perdas.</p></Definicao>
        <Definicao termo="Prémio"><p>O que paga, uma vez por campanha, para ficar protegido.</p></Definicao>
        <Definicao termo="Calculado, autorizado e pago"><p>Calculado: a plataforma fez a conta. Autorizado: a NOSSA confirmou. Pago: o dinheiro foi enviado. Só no fim recebe.</p></Definicao>
        <Definicao termo="Dados em falta"><p>Se a estação não enviar a chuva de vários dias, não contamos esses dias como zero. A decisão fica suspensa até haver dados suficientes.</p></Definicao>
      </section>
      <Equivalencia />
      <section className="pilha" aria-labelledby="t-faq">
        <h2 id="t-faq">Perguntas frequentes</h2>
        <Definicao termo="Como faço o seguro?"><p>Registe a fazenda e a parcela, simule em 5 passos, reveja as condições, envie o pedido e pague o prémio.</p></Definicao>
        <Definicao termo="Preciso de pedir a indemnização?"><p>Não. A plataforma acompanha a chuva todos os dias e calcula sozinha. Avisamos por SMS e aqui nos avisos.</p></Definicao>
        <Definicao termo="Choveu pouco na minha lavra mas o seguro não paga. E agora?"><p>Use "Comunicar problema". A NOSSA analisa e pode pedir uma vistoria de um inspector.</p></Definicao>
        <Definicao termo="O GGPEN deu alerta de seca. Vou receber?"><p>Não só por isso. O alerta do GGPEN avisa. O pagamento depende da chuva medida pelo INAMET.</p></Definicao>
      </section>
    </div>
  )
}
