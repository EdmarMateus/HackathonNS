/** A10 reportar problema, A11 pedidos e visitas, A12 avisos e conta. */
import { useEffect, useMemo, useState } from 'react'
import { Link } from 'react-router'
import { agricultor, auth, casos } from '../../api/servicos'
import { novaChaveIdempotencia } from '../../api/idempotencia'
import type { AssuntoCaso, CasoDetalheResponse } from '../../api/openapi-tipos'
import { usePedido } from '../../hooks/usePedido'
import { Carregando, Conteudo, Vazio } from '../../componentes/Estados'
import { Icone } from '../../componentes/Icone'
import { useSessao } from '../../estado/sessao'
import { dadosMudaram } from '../../estado/dados'
import { Bloco, Cabecalho, Campos, data, dataHora, Etiqueta, ListaPaginada, mensagemDeErro, plural } from '../kit'

/** Limites reais do servidor (Campo:AnexoMaxBytes, AnexosMaxPorRecurso). */
export const ANEXO_MAX_BYTES = 2 * 1024 * 1024
export const ANEXOS_MAX = 6
const TIPOS_ACEITES = ['image/jpeg', 'image/png', 'image/webp']

const ASSUNTOS: [AssuntoCaso, string][] = [['Seca', 'Falta de chuva'], ['ExcessoChuva', 'Excesso de chuva'], ['Pragas', 'Pragas'], ['Pagamento', 'Pagamento'], ['Apolice', 'Apólice'], ['DadosFazenda', 'Dificuldade na fazenda'], ['Reclamacao', 'Reclamação'], ['Outro', 'Outro']]

// ---------- A10 ----------
export function Problema() {
  const s = useSessao()
  const apolices = usePedido((signal) => agricultor.apolices(1, 100, { signal }), [])
  const rascunhoId = new URLSearchParams(window.location.search).get('rascunho') ?? ''
  const rascunhoPedido = usePedido(rascunhoId ? (signal) => casos.obter(rascunhoId, { signal }) : null, [rascunhoId])
  const [form, setForm] = useState({ assunto: 'Seca' as AssuntoCaso, apoliceId: '', descricao: '' })
  const [fotos, setFotos] = useState<File[]>([])
  const [caso, setCaso] = useState<CasoDetalheResponse | null>(null)
  const [erro, setErro] = useState('')
  const [ocupado, setOcupado] = useState(false)
  const [rascunhoGuardado, setRascunhoGuardado] = useState(false)
  // Chaves por acção: reutilizadas se o utilizador repetir depois de uma falha.
  const chaveActualizar = useMemo(() => novaChaveIdempotencia('caso-actualizar'), [form])
  const chaveSubmeter = useMemo(() => novaChaveIdempotencia('caso-submeter'), [])
  const chavesAnexos = useMemo(() => fotos.map((f) => novaChaveIdempotencia(`anexo-${f.size}`)), [fotos])

  useEffect(() => {
    const c = rascunhoPedido.dados
    if (!c) return
    setCaso(c)
    setForm({ assunto: ASSUNTOS.some(([codigo]) => codigo === c.assuntoCodigo) ? c.assuntoCodigo as AssuntoCaso : 'Outro', apoliceId: c.apoliceId ?? '', descricao: c.descricao ?? '' })
    setRascunhoGuardado(c.estado === 'Rascunho')
  }, [rascunhoPedido.dados])

  function mudarForm(proximo: typeof form) { setForm(proximo); setRascunhoGuardado(false) }

  function escolher(lista: FileList | null) {
    setErro('')
    setRascunhoGuardado(false)
    const novos = Array.from(lista ?? [])
    const invalidos = novos.filter((f) => !TIPOS_ACEITES.includes(f.type) || f.size > ANEXO_MAX_BYTES)
    if (invalidos.length) setErro(`Só fotografias JPG, PNG ou WebP até 2 MB. ${plural(invalidos.length, 'ficheiro ficou', 'ficheiros ficaram')} de fora.`)
    const validos = novos.filter((x) => !invalidos.includes(x))
    const vagas = Math.max(0, ANEXOS_MAX - fotos.length)
    if (validos.length > vagas) setErro(`Pode anexar no máximo ${ANEXOS_MAX} fotografias por pedido.`)
    setFotos((f) => [...f, ...validos.slice(0, vagas)])
  }

  function removerFoto(indice: number) { setRascunhoGuardado(false); setFotos((lista) => lista.filter((_, i) => i !== indice)) }

  async function prepararCaso() {
    const assunto = ASSUNTOS.find(([k]) => k === form.assunto)?.[1]
    const campos = { assunto, descricao: form.descricao, assuntoCodigo: form.assunto, apoliceId: form.apoliceId || null }
    return caso?.id ? casos.actualizar(caso.id, campos, chaveActualizar) : casos.criar({ agricultorId: s.agricultorId ?? undefined, ...campos, rascunho: true })
  }

  async function anexarFotos(id: string) {
    for (const [i, f] of fotos.entries()) {
      const fd = new FormData(); fd.append('ficheiro', f)
      await casos.anexar(id, fd, chavesAnexos[i])
    }
  }

  async function guardarRascunho() {
    setErro(''); setOcupado(true)
    try {
      const c = await prepararCaso()
      setCaso(c)
      await anexarFotos(c.id!)
      setFotos([]); setRascunhoGuardado(true); dadosMudaram()
    } catch (x) { setErro(`${mensagemDeErro(x)} O rascunho continua disponível nesta página.`) } finally { setOcupado(false) }
  }

  async function enviar() {
    setErro(''); setOcupado(true)
    try {
      const c = rascunhoGuardado && caso?.id ? caso : await prepararCaso()
      setCaso(c)
      setRascunhoGuardado(true)
      await anexarFotos(c.id!)
      setCaso(await casos.submeter(c.id!, chaveSubmeter)); setFotos([]); dadosMudaram()
    } catch (x) { setErro(`${mensagemDeErro(x)} O texto continua aqui; pode tentar de novo.`) } finally { setOcupado(false) }
  }

  if (rascunhoId && rascunhoPedido.aCarregar) return <Carregando texto="A carregar o rascunho…" />
  if (rascunhoId && rascunhoPedido.erro) return <p className="estado estado-erro" role="alert">{rascunhoPedido.erro}</p>
  if (caso?.estado && caso.estado !== 'Rascunho') return <Bloco className="problema-sucesso"><Cabecalho kicker={caso.referencia ?? caso.numero ?? undefined} titulo="Pedido enviado" accoes={<Etiqueta estado={caso.estado} nome={caso.estadoNome} />}>Resposta prevista até {data(caso.prazoResposta)}. Acompanhe em <Link to="/agricultor/pedidos">Pedidos e visitas</Link>.</Cabecalho></Bloco>
  return (
    <div className="pilha-g problema-pagina">
      <section className="bloco problema-formulario">
        <header className="problema-formulario-titulo"><span className="agricultor-mini-kicker">NOVO PEDIDO</span><h2>Como podemos ajudar?</h2></header>
        <div className="problema-campos">
          <label className="campo"><span>Assunto</span><select value={form.assunto} onChange={(e) => mudarForm({ ...form, assunto: e.target.value as AssuntoCaso })}>{ASSUNTOS.map(([k, rotulo]) => <option key={k} value={k}>{rotulo}</option>)}</select></label>
          <label className="campo"><span>Fazenda / apólice (opcional)</span><select value={form.apoliceId} onChange={(e) => mudarForm({ ...form, apoliceId: e.target.value })}><option value="" disabled={!!caso?.apoliceId}>{apolices.aCarregar ? 'A carregar apólices…' : 'Sem apólice associada'}</option>{(apolices.dados?.itens ?? []).map((a) => <option key={a.id} value={a.id}>{a.fazenda?.nome ?? 'Fazenda'} · {a.parcela?.nome ?? a.referencia ?? a.numero}</option>)}</select></label>
          <label className="campo problema-descricao"><span>Descreva o que aconteceu</span><textarea required rows={5} maxLength={4000} value={form.descricao} onChange={(e) => mudarForm({ ...form, descricao: e.target.value })} placeholder="Use palavras simples e indique quando aconteceu…" /><small>{form.descricao.length} / 4000</small></label>
        </div>
        <label className="problema-upload"><input type="file" accept="image/jpeg,image/png,image/webp" multiple onChange={(e) => { escolher(e.target.files); e.currentTarget.value = '' }} /><Icone nome="camera" tamanho={23} /><strong>Adicionar fotografias</strong><small>JPG, PNG ou WebP · até 2 MB cada · máximo {ANEXOS_MAX}</small></label>
        {fotos.length > 0 && <ul className="problema-ficheiros">{fotos.map((f, i) => <li key={`${f.name}-${f.size}-${i}`}><span>{f.name} · {(f.size / 1024 / 1024).toFixed(1)} MB</span><button type="button" onClick={() => removerFoto(i)} aria-label={`Remover ${f.name}`}>Remover</button></li>)}</ul>}
        <aside className="problema-aviso"><Icone nome="info" tamanho={17} /><div><strong>Antes de enviar</strong><p>O registo não altera o contrato e uma visita não garante indemnização.</p></div></aside>
        {rascunhoGuardado && <p className="problema-guardado" role="status">Rascunho guardado. Pode continuar a editar e enviar quando estiver pronto.</p>}
        {erro && <p className="estado estado-erro" role="alert">{erro}</p>}
        <footer className="problema-accoes"><button className="botao botao-sec" disabled={ocupado} onClick={guardarRascunho}>{ocupado ? 'A guardar…' : 'Guardar rascunho'}</button><button className="botao" disabled={ocupado || form.descricao.trim().length < 5} onClick={enviar}>{ocupado ? 'A enviar…' : 'Enviar pedido'} <Icone nome="avancar" tamanho={16} /></button></footer>
      </section>
    </div>
  )
}

// ---------- A11 ----------
export function Pedidos() {
  const lista = usePedido((s) => casos.listar({}, { signal: s }), [])
  const [aberto, setAberto] = useState('')
  useEffect(() => { if (!aberto && lista.dados?.[0]?.id) setAberto(lista.dados[0].id) }, [aberto, lista.dados])
  return (
    <div className="pilha-g pedidos-visitas-pagina">
      <section className="bloco visitas-seccao">
        <Cabecalho kicker="AGENDA DE CAMPO" titulo="Visitas à sua parcela">Quando um inspector propõe uma data, confirme-a ou peça outra.</Cabecalho>
        <ListaPaginada carregar={(p, t, s) => agricultor.visitas(p, t, { signal: s })} singular="visita" pluralNome="visitas" vazio={{ titulo: 'Nenhuma visita marcada' }}>
          {(itens, recarregar) => <div className="visitas-lista">{itens.map((v) => <article key={v.missaoId} className="bloco visita-cartao">
            <header className="visita-cartao-cabecalho"><div><span className="agricultor-mini-kicker">{v.referencia ?? 'VISITA PROPOSTA'}</span><h3>{v.fazendaNome ?? 'Fazenda'} · {v.parcelaNome ?? 'Parcela'}</h3><p>{v.tipoNome ?? 'Visita à parcela'}</p></div><Etiqueta estado={v.estadoVisita ?? v.estado} nome={v.estadoVisitaNome ?? v.estadoNome} /></header>
            <div className="visita-dados"><div><span>Data proposta</span><strong>{dataHora(v.dataProposta)}</strong></div><div><span>Prazo de resposta</span><strong>{data(v.dataLimite)}</strong></div><div><span>Motivo</span><strong>{v.motivoVisita ?? '—'}</strong></div></div>
            {v.podeResponder && <ResponderVisita missaoId={v.missaoId!} onFeito={recarregar} />}
          </article>)}</div>}
        </ListaPaginada>
      </section>
      <section className="bloco pedidos-seccao">
        <Cabecalho kicker="APOIO AO AGRICULTOR" titulo="Os seus pedidos" />
        <Conteudo pedido={lista} vazio={(l) => l.length === 0 ? <Vazio titulo="Ainda não fez nenhum pedido" /> : null}>
          {(l) => <div className="pedidos-lista"><p className="pedidos-contagem">{plural(l.length, 'pedido', 'pedidos')}</p>{l.map((c) => <article key={c.id} className="bloco pedido-cartao">
            <header className="pedido-cartao-cabecalho"><div><span className="agricultor-mini-kicker">PEDIDO {c.referencia ?? c.numero}</span><h3>{c.assunto ?? 'Pedido de apoio'}</h3><p>Recebido {data(c.criadoEm)}</p></div><Etiqueta estado={c.estado} nome={c.estadoNome} /></header>
            {c.estado === 'Rascunho' ? <Link className="botao-texto" to={`/agricultor/problema?rascunho=${c.id}`}>Continuar rascunho <Icone nome="avancar" tamanho={15} /></Link> : <><button className="botao-texto pedido-abrir" onClick={() => setAberto(aberto === c.id ? '' : c.id!)}>{aberto === c.id ? 'Fechar andamento' : 'Acompanhar pedido'} <Icone nome={aberto === c.id ? 'voltar' : 'avancar'} tamanho={15} /></button>{aberto === c.id && <PedidoAndamento id={c.id!} />}</>}
          </article>)}</div>}
        </Conteudo>
      </section>
    </div>
  )
}

function ResponderVisita({ missaoId, onFeito }: { missaoId: string; onFeito: () => void }) {
  const chave = useMemo(() => novaChaveIdempotencia('visita'), [])
  const [novaData, setNovaData] = useState('')
  const [erro, setErro] = useState('')
  const [ocupado, setOcupado] = useState(false)
  async function responder(aceitar: boolean) {
    setErro(''); setOcupado(true)
    try { await agricultor.responderVisita(missaoId, aceitar ? { aceitar: true } : { aceitar: false, novaData: new Date(novaData).toISOString() }, chave); onFeito(); dadosMudaram() } catch (x) { setErro(mensagemDeErro(x)) } finally { setOcupado(false) }
  }
  return <div className="pilha">
    <div className="linha"><button className="botao" disabled={ocupado} onClick={() => responder(true)}>Confirmar a visita</button></div>
    <div className="linha"><label className="campo"><span>Ou pedir outra data</span><input type="datetime-local" value={novaData} onChange={(e) => setNovaData(e.target.value)} /></label><button className="botao botao-sec" disabled={ocupado || !novaData} onClick={() => responder(false)}>Pedir esta data</button></div>
    {erro && <p className="estado estado-erro" role="alert">{erro}</p>}
  </div>
}

/** Andamento e conversa do caso; mantém visíveis apenas as mensagens destinadas ao agricultor. */
function PedidoAndamento({ id }: { id: string }) {
  const c = usePedido((s) => casos.obter(id, { signal: s }), [id])
  const [texto, setTexto] = useState('')
  const [erro, setErro] = useState('')
  const [ocupado, setOcupado] = useState(false)
  async function enviar() {
    setErro(''); setOcupado(true)
    try { await casos.mensagem(id, { texto, visivelAgricultor: true }); setTexto(''); c.recarregar(); dadosMudaram() } catch (x) { setErro(mensagemDeErro(x)) } finally { setOcupado(false) }
  }
  return <Conteudo pedido={c}>{(d) => {
    const visiveis = (d.linhaDoTempo ?? []).filter((e) => e.visivelAgricultor !== false)
    const proxima = d.etapas?.find((etapa) => etapa.estado === 'Actual')
    return <div className="pedido-andamento">
      <ol className="pedido-etapas">{(d.etapas ?? []).map((etapa, i) => <li className={`pedido-etapa ${etapa.estado?.toLowerCase() ?? 'pendente'}`} key={etapa.codigo ?? i}><span>{etapa.estado === 'Concluida' ? <Icone nome="certo" tamanho={14} /> : i + 1}</span><div><strong>{etapa.nome ?? etapa.codigo}</strong><small>{etapa.textoCliente ?? etapa.estado}</small></div></li>)}</ol>
      <aside className="pedido-proximo-passo"><span className="agricultor-mini-kicker">PRÓXIMO PASSO</span><h4>{proxima?.nome ?? (d.estado === 'Concluido' ? 'Pedido concluído' : d.estadoNome ?? 'Pedido em acompanhamento')}</h4><p>{proxima?.textoCliente ?? d.motivoPrioridade ?? 'A equipa irá actualizar o estado do pedido.'}</p><small>Uma visita não garante indemnização nem altera a cobertura contratada.</small></aside>
      <section className="pedido-conversa"><h4>Mensagens</h4>{visiveis.length === 0 ? <p className="secundario">Ainda não há mensagens neste pedido.</p> : <ol className="pedido-mensagens">{visiveis.map((e) => <li className={e.perfil === 'Agricultor' ? 'propria' : 'recebida'} key={e.id}><small>{dataHora(e.em)} · {e.perfil === 'Agricultor' ? 'Você' : 'NOSSA'}</small><p>{e.texto}</p></li>)}</ol>}
        {d.estado !== 'Concluido' && <div className="pedido-responder"><label className="campo"><span>Responder à equipa</span><textarea rows={3} maxLength={4000} value={texto} onChange={(e) => setTexto(e.target.value)} placeholder="Escreva uma mensagem…" /></label><button className="botao" disabled={ocupado || texto.trim().length < 2} onClick={enviar}>{ocupado ? 'A enviar…' : 'Enviar mensagem'} <Icone nome="avancar" tamanho={15} /></button></div>}
        {erro && <p className="estado estado-erro" role="alert">{erro}</p>}
      </section>
    </div>
  }}</Conteudo>
}

// ---------- A12 ----------
export function Avisos() {
  const s = useSessao()
  const lista = usePedido((sig) => agricultor.notificacoes({ signal: sig }), [])
  const [senha, setSenha] = useState({ actual: '', nova: '' })
  const [msg, setMsg] = useState('')
  const [erro, setErro] = useState('')
  async function lida(id: string) { setErro(''); try { await agricultor.marcarLida(id); lista.recarregar(); dadosMudaram() } catch (x) { setErro(mensagemDeErro(x)) } }
  async function alterar() {
    setMsg(''); setErro('')
    try { await auth.alterarPalavraPasse({ palavraPasseActual: senha.actual, palavraPasseNova: senha.nova }); setSenha({ actual: '', nova: '' }); setMsg('Palavra-passe alterada. As outras sessões foram terminadas.') } catch (x) { setErro(mensagemDeErro(x)) }
  }
  return (
    <div className="pilha-g ajuda-conta-pagina">
      <nav className="ajuda-cartoes" aria-label="Atalhos de ajuda e conta">
        <a className="bloco ajuda-cartao" href="#dados-pessoais"><span className="ajuda-cartao-icone"><Icone nome="pessoa" /></span><span><strong>Dados pessoais</strong><small>Contacto verificado e preferências</small></span><Icone nome="avancar" tamanho={16} /></a>
        <a className="bloco ajuda-cartao" href="#notificacoes"><span className="ajuda-cartao-icone"><Icone nome="sino" /></span><span><strong>Notificações</strong><small>Cobranças, clima e visitas</small></span><Icone nome="avancar" tamanho={16} /></a>
        <a className="bloco ajuda-cartao" href="#ajuda-seguro"><span className="ajuda-cartao-icone"><Icone nome="info" /></span><span><strong>Ajuda sobre o seguro</strong><small>Respostas simples por tarefa</small></span><Icone nome="avancar" tamanho={16} /></a>
        <a className="bloco ajuda-cartao ajuda-cartao-termos" href="#termos"><span className="ajuda-cartao-icone"><Icone nome="documento" /></span><span><strong>Termos e privacidade</strong><small>Condições e dados da conta</small></span><Icone nome="avancar" tamanho={16} /></a>
        <article id="ajuda-seguro" className="bloco ajuda-pergunta-destaque"><span>Uma dúvida frequente</span><strong>Previsão e valor observado são diferentes.</strong><p>A previsão ajuda no planeamento. O pagamento do seguro usa o indicador e a fonte definidos na sua apólice.</p></article>
      </nav>
      {erro && <p className="estado estado-erro" role="alert">{erro}</p>}
      <div className="ajuda-conta-grelha">
        <section id="notificacoes" className="bloco ajuda-conta-seccao">
          <Cabecalho kicker="ACTIVIDADE DA CONTA" titulo="Notificações">{lista.dados ? plural(lista.dados.filter((n) => !n.lida).length, 'aviso por ler', 'avisos por ler') : 'Avisos sobre a sua actividade e apólice.'}</Cabecalho>
          <Conteudo pedido={lista} vazio={(l) => l.length === 0 ? <Vazio titulo="Sem notificações" /> : null}>
            {(l) => <ol className="lista-avisos">{l.map((n) => <li key={n.id} className={n.lida ? '' : 'nova'}><span className={`aviso-icone aviso-${(n.tipo ?? '').toLowerCase()}`}><Icone nome="sino" tamanho={19} /></span><div className="aviso-corpo"><header><span className="aviso-categoria">{n.tipoNome ?? 'Aviso'}</span>{!n.lida && <span className="aviso-novo">Novo</span>}<time>{dataHora(n.criadaEm)}</time></header><strong className="aviso-titulo">{n.titulo ?? 'Actualização da conta'}</strong><p>{n.mensagem ?? n.preVisualizacao}</p>{!n.lida && <button className="botao-texto" onClick={() => lida(n.id!)}><Icone nome="certo" tamanho={16} /> Marcar como lido</button>}</div></li>)}</ol>}
          </Conteudo>
        </section>
        <section id="dados-pessoais" className="bloco ajuda-conta-seccao">
          <Cabecalho kicker="DADOS PESSOAIS" titulo={s.nome}>{s.eu?.email ?? 'Dados da sessão do agricultor'}</Cabecalho>
          <dl className="conta-cartao"><div className="conta-linha"><dt>Nome</dt><dd>{s.nome || '—'}</dd></div><div className="conta-linha"><dt>Email de acesso</dt><dd>{s.eu?.email ?? '—'}</dd></div><div className="conta-linha"><dt>Perfil</dt><dd>Agricultor</dd></div></dl>
          <h3>Alterar palavra-passe</h3>
          <label className="campo"><span>Palavra-passe actual</span><input type="password" autoComplete="current-password" value={senha.actual} onChange={(e) => setSenha({ ...senha, actual: e.target.value })} /></label>
          <label className="campo"><span>Nova palavra-passe (mín. 10 caracteres)</span><input type="password" autoComplete="new-password" value={senha.nova} onChange={(e) => setSenha({ ...senha, nova: e.target.value })} /></label>
          {msg && <p className="ajuda-msg" role="status">{msg}</p>}
          <button className="botao botao-sec" disabled={!senha.actual || senha.nova.length < 10} onClick={alterar}>Alterar palavra-passe</button>
        </section>
        <section id="termos" className="bloco ajuda-conta-seccao ajuda-termos"><Cabecalho kicker="INFORMAÇÃO" titulo="Termos e privacidade">Os dados da sua conta são usados para gerir o seguro, as apólices e o apoio prestado. Para corrigir dados pessoais ou esclarecer o tratamento de informação, contacte a equipa NOSSA através de um pedido de apoio.</Cabecalho><Link className="botao-texto" to="/agricultor/problema">Pedir apoio à NOSSA <Icone nome="avancar" tamanho={15} /></Link></section>
      </div>
    </div>
  )
}
