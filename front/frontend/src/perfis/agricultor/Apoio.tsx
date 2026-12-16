import { useState } from 'react'
import { Link } from 'react-router'
import { api, ApiErro } from '../../api'
import type { Caso, Notificacao } from '../../api/tipos'
import { Seleccao } from '../../componentes/Campo'
import { Carregando, Conteudo, Erro, NaoDisponivel } from '../../componentes/Estados'
import { BadgeCaso } from '../../componentes/EstadoBadge'
import { Definicao, Equivalencia } from '../../componentes/Texto'
import { Icone, type NomeIcone } from '../../componentes/Icone'
import { usePedido } from '../../hooks/usePedido'
import { dadosMudaram, mostrarToast } from '../../estado/dados'
import { dataHora } from '../../dominio/formato'
import { useAgricultor } from './contexto'

const MOTIVOS = ['Dificuldade na fazenda', 'Choveu pouco na minha lavra, mas o seguro diz que choveu o suficiente', 'O valor está errado', 'Ainda não recebi o pagamento', 'Quero mudar os meus dados', 'Outro assunto']

/** Comunicar problema e acompanhar pedido (casos), com protocolo e mensagens visíveis. */
export function Problema() {
  const { pedido, apoliceActual } = useAgricultor()
  const agricultorId = pedido.dados?.agricultor.id
  const fazendas = pedido.dados?.fazendas ?? []
  const casos = usePedido<Caso[]>(agricultorId ? (signal) => api.casos({ agricultorId }, { signal }) : null, [agricultorId])
  const [f, setF] = useState(() => { try { return JSON.parse(localStorage.getItem('agro.rascunhoProblema') ?? 'null') ?? { motivo: MOTIVOS[0], fazendaId: '', descricao: '' } } catch { return { motivo: MOTIVOS[0], fazendaId: '', descricao: '' } } })
  const [fotos, setFotos] = useState<File[]>([])
  const [erro, setErro] = useState('')
  const [aEnviar, setAEnviar] = useState(false)
  const [resposta, setResposta] = useState<Record<string, string>>({})

  if (!api.disponivel('casos')) return <div className="pilha-g"><NaoDisponivel funcao="O registo de pedidos (casos)" /></div>

  async function enviar(e: React.FormEvent) {
    e.preventDefault()
    if (!f.descricao.trim()) { setErro('Conte em poucas palavras o que aconteceu.'); return }
    setAEnviar(true); setErro('')
    try {
      const fazenda = fazendas.find((x) => x.id === f.fazendaId) ?? fazendas[0]
      const apolice = pedido.dados?.apolices.find((a) => pedido.dados?.parcelas.some((p) => p.id === a.parcelaId && p.fazendaId === fazenda?.id))
      const descricao = `${f.descricao.trim()}${fazenda ? `\n\nFazenda: ${fazenda.nome}` : ''}`
      const c = await api.criarCaso({ agricultorId: agricultorId!, apoliceId: apolice?.id ?? (fazenda ? undefined : apoliceActual?.id), tipo: 'ReclamacaoAgricultor', titulo: f.motivo, descricao })
      setF({ ...f, descricao: '' }); setFotos([]); localStorage.removeItem('agro.rascunhoProblema'); dadosMudaram()
      mostrarToast({ titulo: `Pedido ${c.protocolo} enviado`, texto: 'Guarde este número para acompanhar.', tom: 'folha' })
    } catch (x) { setErro(x instanceof ApiErro ? x.message : 'Não foi possível enviar. O texto continua aqui; tente de novo.') } finally { setAEnviar(false) }
  }
  async function responder(c: Caso) {
    const t = resposta[c.id]?.trim()
    if (!t) return
    try { await api.mensagemCaso(c.id, t, 'Agricultor', true); setResposta({ ...resposta, [c.id]: '' }); dadosMudaram() } catch (x) { mostrarToast({ titulo: 'Mensagem não enviada', texto: x instanceof ApiErro ? x.message : '', tom: 'laterite' }) }
  }

  return (
    <div className="pilha-g problema-pagina">
      <form className="bloco pilha form problema-formulario" onSubmit={enviar} noValidate>
        <header><p className="pagina-kicker">NOVO PEDIDO</p><h2>Como podemos ajudar?</h2></header>
        <div className="problema-campos-duplos">
          <Seleccao rotulo="Assunto" valor={f.motivo} onMudar={(v) => setF({ ...f, motivo: v })} opcoes={MOTIVOS.map((m) => ({ valor: m, nome: m }))} />
          <Seleccao rotulo="Fazenda" valor={f.fazendaId || fazendas[0]?.id || ''} onMudar={(v) => setF({ ...f, fazendaId: v })} opcoes={fazendas.map((x) => ({ valor: x.id, nome: x.nome }))} />
        </div>
        <div className="campo"><label htmlFor="desc">Descreva o que aconteceu</label><div className="campo-caixa"><textarea id="desc" rows={5} placeholder="Use palavras simples e indique quando aconteceu…" value={f.descricao} onChange={(e) => setF({ ...f, descricao: e.target.value })} aria-describedby="desc-a" /></div><p id="desc-a" className="campo-ajuda">{apoliceActual ? `Apólice actual: ${apoliceActual.numero}.` : 'Pode enviar o pedido sem uma apólice associada.'} Respondemos em até 2 dias úteis.</p></div>
        <label className="problema-upload" htmlFor="fotos-problema"><Icone nome="camera" tamanho={22} /><strong>Adicionar fotografias</strong><small>JPG ou PNG · máximo 10 MB por imagem</small><input id="fotos-problema" type="file" accept="image/jpeg,image/png" multiple onChange={(e) => { const seleccionadas = Array.from(e.target.files ?? []); const validas = seleccionadas.filter((x) => x.size <= 10 * 1024 * 1024); setFotos(validas); if (validas.length !== seleccionadas.length) setErro('Cada fotografia deve ter no máximo 10 MB.') }} /></label>
        {fotos.length > 0 && <p className="pequeno secundario">{fotos.map((x) => x.name).join(' · ')} — os anexos ainda não são aceites pelo serviço de pedidos.</p>}
        <aside className="problema-aviso"><Icone nome="aviso" tamanho={18} /><span><strong>Antes de enviar</strong><small>O registo não altera o contrato e uma visita não garante indemnização.</small></span></aside>
        {erro && <p className="erro-texto" role="alert">{erro}</p>}
        <footer className="problema-accoes"><button type="button" className="botao botao-sec" onClick={() => { localStorage.setItem('agro.rascunhoProblema', JSON.stringify(f)); mostrarToast({ titulo: 'Rascunho guardado', texto: 'Pode continuar a preencher este pedido mais tarde.', tom: 'folha' }) }}>Guardar rascunho</button><button className="botao" disabled={aEnviar}>{aEnviar ? 'A enviar…' : <>Enviar pedido <Icone nome="avancar" /></>}</button></footer>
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
    <div className="pilha-g avisos-pagina">
      <Conteudo pedido={lista} vazio={(l) => (l.length === 0 ? <div className="bloco avisos-vazio"><span className="ajuda-cartao-icone"><Icone nome="sino" /></span><strong>Está tudo em dia</strong><p className="secundario">Quando houver novidades sobre o clima, o seguro ou os seus pedidos, aparecem aqui.</p></div> : null)}>
        {(l) => (
          <ul className="lista-avisos">
            {[...l].sort((a, b) => b.criadaEm.localeCompare(a.criadaEm)).map((n) => (
              <li key={n.id} className={n.lida ? 'lida' : 'nova'}>
                <span className={`aviso-icone aviso-${n.tipo.toLowerCase()}`}><Icone nome={iconeAviso(n.tipo)} tamanho={19} /></span>
                <div className="aviso-corpo">
                  <header><span className="aviso-categoria">{n.tipoNome}</span>{!n.lida && <span className="aviso-novo">Novo</span>}<time dateTime={n.criadaEm}>{dataHora(n.criadaEm)}</time></header>
                  <strong className="aviso-titulo">{n.titulo}</strong>
                  <p>{n.mensagem}</p>
                  {!n.lida && <button className="botao-texto" onClick={() => lida(n)}>Marcar como lido</button>}
                </div>
              </li>
            ))}
          </ul>
        )}
      </Conteudo>
    </div>
  )
}

function iconeAviso(tipo: Notificacao['tipo']): NomeIcone {
  switch (tipo) {
    case 'ApoliceActiva': return 'escudo'
    case 'ApoliceRecusada': return 'cruz'
    case 'AlertaChuva': return 'chuva'
    case 'Indemnizacao': return 'moeda'
    case 'SemIndemnizacao': return 'info'
    case 'Caso': return 'mensagem'
  }
}

export function PedidosVisitas() {
  const { pedido } = useAgricultor()
  const agricultorId = pedido.dados?.agricultor.id
  const casos = usePedido<Caso[]>(agricultorId ? (signal) => api.casos({ agricultorId }, { signal }) : null, [agricultorId])
  if (!api.disponivel('casos')) return <div className="pilha-g"><NaoDisponivel funcao="O acompanhamento de pedidos" /></div>
  return (
    <div className="pilha-g pedidos-visitas">
      <header className="pagina-topo"><div><p className="pagina-kicker">ACOMPANHAMENTO</p><p className="secundario">Veja o andamento dos pedidos que enviou e as actualizações da equipa.</p></div></header>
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
    <div className="pilha-g ajuda-conta-pagina">
      <nav className="ajuda-cartoes" aria-label="Ajuda e conta">
        <a className="bloco ajuda-cartao" href="#dados-pessoais"><span className="ajuda-cartao-icone"><Icone nome="pessoa" /></span><span><strong>Dados pessoais</strong><small>Contacto verificado e preferências</small></span><Icone nome="avancar" tamanho={17} /></a>
        <Link className="bloco ajuda-cartao" to="/agricultor/avisos"><span className="ajuda-cartao-icone"><Icone nome="sino" /></span><span><strong>Notificações</strong><small>Cobranças, clima e visitas</small></span><Icone nome="avancar" tamanho={17} /></Link>
        <a className="bloco ajuda-cartao" href="#perguntas-frequentes"><span className="ajuda-cartao-icone"><Icone nome="ajuda" /></span><span><strong>Ajuda sobre o seguro</strong><small>Respostas simples por tarefa</small></span><Icone nome="avancar" tamanho={17} /></a>
        <a className="bloco ajuda-cartao ajuda-cartao-termos" href="#palavras-seguro"><span className="ajuda-cartao-icone"><Icone nome="documento" /></span><span><strong>Termos e privacidade</strong><small>Condições sempre acessíveis</small></span><Icone nome="avancar" tamanho={17} /></a>
        <article className="bloco ajuda-pergunta-destaque"><span>Uma dúvida frequente</span><strong>Previsão e valor observado são diferentes.</strong><p>A previsão ajuda no planeamento. O pagamento do seguro usa o indicador e a fonte definidos na sua apólice.</p></article>
      </nav>

      <div className="duas-colunas">
        <section id="dados-pessoais" className="bloco conta-cartao" aria-labelledby="t-conta">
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

      <section id="palavras-seguro" className="pilha" aria-labelledby="t-gl">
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
      <section id="perguntas-frequentes" className="pilha" aria-labelledby="t-faq">
        <h2 id="t-faq">Perguntas frequentes</h2>
        <Definicao termo="Como faço o seguro?"><p>Registe a fazenda e a parcela, simule em 5 passos, reveja as condições, envie o pedido e pague o prémio.</p></Definicao>
        <Definicao termo="Preciso de pedir a indemnização?"><p>Não. A plataforma acompanha a chuva todos os dias e calcula sozinha. Avisamos por SMS e aqui nos avisos.</p></Definicao>
        <Definicao termo="Choveu pouco na minha lavra mas o seguro não paga. E agora?"><p>Use "Comunicar problema". A NOSSA analisa e pode pedir uma vistoria de um inspector.</p></Definicao>
        <Definicao termo="O GGPEN deu alerta de seca. Vou receber?"><p>Não só por isso. O alerta do GGPEN avisa. O pagamento depende da chuva medida pelo INAMET.</p></Definicao>
      </section>
    </div>
  )
}
