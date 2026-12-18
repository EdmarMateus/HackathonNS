/** I01 o meu trabalho, I02 missão (proposta de visita, preparação, check-in, fotografias, relatório), I08 sincronização. Escritas passam pela fila offline. */
import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router'
import { campo } from '../../api/servicos'
import { usePedido } from '../../hooks/usePedido'
import { Conteudo, Vazio } from '../../componentes/Estados'
import { Icone } from '../../componentes/Icone'
import { dadosMudaram } from '../../estado/dados'
import { filaCampo, ROTULO_OPERACAO, validarEvidencia, type ItemFila, type OperacaoCampo } from '../../campo/fila'
import { Bloco, Cabecalho, Campos, data, dataHora, Etiqueta, mensagemDeErro, numero, plural } from '../kit'

function useFila() {
  const [itens, setItens] = useState<ItemFila[]>([])
  useEffect(() => {
    let vivo = true
    const ler = () => { void filaCampo.listar().then((l) => { if (vivo) setItens(l) }) }
    ler()
    const parar = filaCampo.ouvir(ler)
    const online = () => { void filaCampo.reenviarPendentes().then(() => dadosMudaram()) }
    window.addEventListener('online', online)
    return () => { vivo = false; parar(); window.removeEventListener('online', online) }
  }, [])
  return itens
}

/** Põe na fila e tenta já; sem rede fica guardado e é reenviado com a mesma chave. */
async function registar(missaoId: string, op: OperacaoCampo) {
  const item = await filaCampo.enfileirar(missaoId, op)
  const r = await filaCampo.tentar(item)
  if (r === 'enviada') dadosMudaram()
  return r
}
const TEXTO_RESULTADO = { enviada: 'Enviado.', pendente: 'Sem ligação: ficou guardado e será reenviado.', limite: 'Limite de envios atingido: ficou guardado e será reenviado.', rejeitada: 'O servidor recusou: veja o motivo em Sincronização.' }

export function Inicio() {
  const d = usePedido((s) => campo.inicio({ signal: s }), [])
  const fila = useFila()
  return (
    <div className="pilha-g">
      {fila.length > 0 && <p className="estado"><Icone nome="servidor" tamanho={16} /> {plural(fila.length, 'operação por enviar', 'operações por enviar')}. <Link to="/inspector/sincronizacao">Ver</Link></p>}
      <Conteudo pedido={d}>{(x) => {
        const prioritarias = x.prioritarias?.[0] ?? x.atribuidas?.find((m) => m.prioritaria) ?? x.atribuidas?.[0]
        const dataHero = prioritarias?.dataProposta ?? prioritarias?.dataLimite
        const tarefas = x.proximasTarefas ?? []
        return <div className="inspector-inicio">
          <div className="dashboard-overview inspector-resumo-topo">
            <section className="dashboard-hero dashboard-hero-inspector inspector-boas-vindas">
              <div><p className="pagina-kicker">O MEU TRABALHO</p><h2>{prioritarias ? `Próxima missão: ${prioritarias.provincia ?? 'por confirmar'}` : 'As suas missões e tarefas'}</h2><p><Icone nome="localizacao" tamanho={16} />{prioritarias ? [prioritarias.fazendaNome, prioritarias.parcelaNome, prioritarias.provincia].filter(Boolean).join(' · ') : 'Não há missão prioritária atribuída neste momento.'}</p></div>
              {dataHero && <div className="dashboard-date"><strong>{new Intl.DateTimeFormat('pt-PT', { day: '2-digit', timeZone: 'Africa/Luanda' }).format(new Date(dataHero))}</strong><span>{new Intl.DateTimeFormat('pt-PT', { month: 'short', timeZone: 'Africa/Luanda' }).format(new Date(dataHero)).replace('.', '').toUpperCase()}</span></div>}
            </section>
            <Bloco className="dashboard-stat inspector-stat-missoes"><span>Missões atribuídas</span><strong>{numero(x.missoesAtribuidas ?? 0)}</strong><small>{plural(x.prioritarias?.length ?? 0, 'prioritária', 'prioritárias')}</small></Bloco>
          </div>
          <div className="dashboard-metrics dashboard-inspector-metrics inspector-metricas">
            <Bloco className="dashboard-stat"><span>Visitas agendadas</span><strong>{numero(x.visitasAgendadas ?? 0)}</strong><small>{x.proximaVisita?.dataProposta ? `Próxima: ${dataHora(x.proximaVisita.dataProposta)}` : 'Sem visita próxima registada'}</small></Bloco>
            <Bloco className="dashboard-stat"><span>Rascunhos por enviar</span><strong>{numero(x.rascunhosPorEnviar ?? 0)}</strong><small className="dashboard-badge-warning">{fila.length ? plural(fila.length, 'operação local pendente', 'operações locais pendentes') : 'Sem operações locais pendentes'}</small></Bloco>
          </div>
          {prioritarias ? <section className="dashboard-hero dashboard-hero-inspector inspector-missao-prioritaria">
            <div><Etiqueta estado={prioritarias.prioritaria ? 'Alta' : prioritarias.estado} nome={prioritarias.prioritaria ? 'Prioridade alta' : 'Missão atribuída'} /><small className="inspector-ref-missao">{prioritarias.referencia}</small>
              <h2>{prioritarias.tipo === 'VerificacaoDeEvento' ? 'Verificar evento reportado' : prioritarias.tipo === 'Outro' ? prioritarias.objectivo ?? 'Outra intervenção' : 'Verificar estado da cultura'}</h2>
              <p><Icone nome="pessoa" tamanho={16} /> {prioritarias.fazendaNome ?? 'Fazenda não indicada'} · {prioritarias.parcelaNome ?? 'Parcela não indicada'}</p>
              <p><Icone nome="localizacao" tamanho={16} /> {prioritarias.provincia ?? 'Província não indicada'}</p>
              <footer><span><Icone nome="documento" tamanho={16} /> {dataHero ? dataHora(dataHero) : `Prazo ${data(prioritarias.dataLimite)}`}</span><Link className="botao botao-claro" to={`/inspector/missoes/${prioritarias.id}`}>Ver missão <Icone nome="avancar" /></Link></footer>
            </div>
          </section> : <Bloco><Vazio titulo="Sem missões atribuídas">Quando receber uma missão, os detalhes e próximos passos aparecerão aqui.</Vazio></Bloco>}
          <Bloco className="dashboard-task-list"><Cabecalho kicker="AGENDA" titulo="Próximas tarefas" accoes={<Link to="/inspector" className="botao-texto">Ver missões <Icone nome="avancar" /></Link>} />
            {tarefas.length ? <ol className="inspector-proximas-tarefas">{tarefas.slice(0, 4).map((t) => <li key={`${t.missaoId}-${t.tarefa}`}><Link className="inspector-tarefa-data" to={`/inspector/missoes/${t.missaoId}`}>{t.prazo ? new Intl.DateTimeFormat('pt-PT', { day: '2-digit', month: 'short', timeZone: 'Africa/Luanda' }).format(new Date(t.prazo)) : '—'}</Link><span><Link className="ligacao-alvo" to={`/inspector/missoes/${t.missaoId}`}><strong>{t.tarefa}</strong></Link><small>{t.referencia}{t.prazo ? ` · ${dataHora(t.prazo)}` : ''}</small></span><Etiqueta estado="Pendente" nome="Por tratar" /></li>)}</ol> : <Vazio titulo="Sem tarefas próximas">As tarefas ligadas às suas missões aparecerão nesta lista.</Vazio>}
          </Bloco>
          {(x.atribuidas?.length ?? 0) > 1 && <Bloco><Cabecalho kicker="MISSÕES" titulo="Todas as missões atribuídas" />{x.atribuidas!.map((m) => <p className="linha" key={m.id}><Link className="ligacao-alvo" to={`/inspector/missoes/${m.id}`}><strong>{m.referencia}</strong></Link><span>{m.fazendaNome} · {m.provincia}</span><Etiqueta estado={m.estado} /></p>)}</Bloco>}
        </div>
      }}</Conteudo>
    </div>
  )
}

export function Missao() {
  const { id = '' } = useParams()
  const m = usePedido((s) => campo.missao(id, { signal: s }), [id])
  const ev = usePedido((s) => campo.evidencias(id, { signal: s }), [id])
  const rel = usePedido((s) => campo.relatorio(id, { signal: s }), [id])
  const fila = useFila().filter((i) => i.missaoId === id)
  const [msg, setMsg] = useState('')
  const [contacto, setContacto] = useState('')
  const [visita, setVisita] = useState({ data: '', motivo: '' })
  const [notas, setNotas] = useState('')
  const [relatorio, setRelatorio] = useState({ faseCultura: '', extensaoDanosPct: '', causaProvavel: '', observacoes: '', recomendacao: '' })
  const [legenda, setLegenda] = useState('')

  async function fazer(op: OperacaoCampo) {
    setMsg('')
    try { setMsg(TEXTO_RESULTADO[await registar(id, op)]); m.recarregar(); ev.recarregar(); rel.recarregar() } catch (x) { setMsg(mensagemDeErro(x)) }
  }
  async function verContacto() {
    try { const c = await campo.contacto(id); setContacto(`${c.agricultorNome}: ${c.telefone}${c.aviso ? ` (${c.aviso})` : ''}`) } catch (x) { setContacto(mensagemDeErro(x)) }
  }
  function checkIn() {
    if (!navigator.geolocation) { void fazer({ tipo: 'checkIn', corpo: {} }); return }
    navigator.geolocation.getCurrentPosition(
      (p) => { void fazer({ tipo: 'checkIn', corpo: { latitude: p.coords.latitude, longitude: p.coords.longitude, precisaoM: p.coords.accuracy } }) },
      () => setMsg('Não foi possível obter a localização. Autorize o GPS e tente de novo.'), { enableHighAccuracy: true, timeout: 20000 })
  }
  async function fotografias(lista: FileList | null) {
    setMsg('')
    const ja = (ev.dados?.length ?? 0) + fila.filter((i) => i.tipo === 'evidencia').length
    for (const [n, f] of Array.from(lista ?? []).entries()) {
      const problema = validarEvidencia(f, ja + n)
      if (problema) { setMsg(`${f.name}: ${problema}`); return }
      await fazer({ tipo: 'evidencia', ficheiro: f, nome: f.name, legenda: legenda || undefined, capturadoEm: new Date(f.lastModified).toISOString() })
    }
    setLegenda('')
  }

  return (
    <div className="pilha-g">
      <Link to="/inspector" className="botao-texto"><Icone nome="voltar" /> O meu trabalho</Link>
      <Conteudo pedido={m}>{(x) => <>
        <Bloco>
          <Cabecalho kicker={x.referencia ?? undefined} titulo={`${x.parcela?.nomeFazenda ?? ''} · ${x.parcela?.nomeParcela ?? ''}`} accoes={<Etiqueta estado={x.estado} />}>{x.tipo === 'VistoriaDeParcela' ? 'Vistoria de parcela' : x.tipo === 'Outro' ? x.objectivo ?? 'Outra intervenção' : 'Verificação de evento'} · prazo {data(x.dataLimite)}</Cabecalho>
          <Campos itens={[['Objectivo', x.objectivo ?? '—'], ['Instruções', x.instrucoes ?? '—'], ['Local', `${x.parcela?.localizacao?.provinciaNome ?? ''} · ${x.parcela?.localizacao?.municipio ?? ''}`], ['Área', `${numero(x.parcela?.areaHectares ?? 0)} ha`], ['Visita', x.dataProposta ? `${dataHora(x.dataProposta)} · ${x.estadoVisita ?? ''}` : 'Por propor']]} />
          {(x.passos?.length ?? 0) > 0 && <ol className="passos-missao">{x.passos!.map((p) => <li key={p.passo}><Etiqueta estado={p.estado} nome={p.nome} /></li>)}</ol>}
          <div className="linha"><button className="botao botao-sec" onClick={verContacto}><Icone nome="pessoa" /> Ver contacto do agricultor</button>{contacto && <span>{contacto}</span>}</div>
        </Bloco>
        {msg && <p role="status" className="estado">{msg}</p>}
        <Bloco>
          <Cabecalho titulo="1. Propor data de visita" />
          <div className="linha"><label className="campo"><span>Data e hora</span><input type="datetime-local" value={visita.data} onChange={(e) => setVisita({ ...visita, data: e.target.value })} /></label><label className="campo"><span>Motivo</span><input value={visita.motivo} onChange={(e) => setVisita({ ...visita, motivo: e.target.value })} /></label>
            <button className="botao" disabled={!visita.data} onClick={() => fazer({ tipo: 'proporVisita', corpo: { data: new Date(visita.data).toISOString(), motivo: visita.motivo || null } })}>Propor</button></div>
        </Bloco>
        <Bloco>
          <Cabecalho titulo="2. Preparar e fazer check-in" />
          <label className="campo"><span>Notas de preparação</span><input value={notas} onChange={(e) => setNotas(e.target.value)} /></label>
          <div className="linha"><button className="botao botao-sec" onClick={() => fazer({ tipo: 'preparacao', corpo: { checklist: ['Contacto confirmado', 'Equipamento'], notas: notas || null } })}>Marcar preparada</button>
            <button className="botao" onClick={checkIn}><Icone nome="localizacao" /> Check-in com GPS</button></div>
          {x.checkIn && <p className="secundario">Check-in {dataHora(x.checkIn.em)}{x.checkIn.distanciaM != null && ` · a ${numero(x.checkIn.distanciaM)} m da parcela`}{x.checkIn.foraDoRaio && ' (fora do raio)'}</p>}
        </Bloco>
        <Bloco>
          <Cabecalho titulo="3. Fotografias">JPG, PNG ou WebP até 2 MB, no máximo 6 por missão. Sem rede ficam guardadas no aparelho.</Cabecalho>
          <label className="campo"><span>Legenda (opcional)</span><input value={legenda} onChange={(e) => setLegenda(e.target.value)} /></label>
          <label className="campo"><span>Escolher ou tirar fotografias</span><input type="file" accept="image/jpeg,image/png,image/webp" capture="environment" multiple onChange={(e) => { void fotografias(e.target.files); e.target.value = '' }} /></label>
          <Conteudo pedido={ev}>{(l) => <p className="secundario">{plural(l.length, 'fotografia enviada', 'fotografias enviadas')}{l.length > 0 && `: ${l.map((a) => a.legenda ?? a.nomeFicheiro).join(', ')}`}</p>}</Conteudo>
        </Bloco>
        <Bloco>
          <Cabecalho titulo="4. Relatório" accoes={rel.dados && <Etiqueta estado={rel.dados.estado} nome={rel.dados.estadoNome} />} />
          <div className="duas-colunas">
            <label className="campo"><span>Fase da cultura</span><input value={relatorio.faseCultura} placeholder={rel.dados?.rascunho?.faseCultura ?? ''} onChange={(e) => setRelatorio({ ...relatorio, faseCultura: e.target.value })} /></label>
            <label className="campo"><span>Extensão dos danos (%)</span><input inputMode="numeric" value={relatorio.extensaoDanosPct} onChange={(e) => setRelatorio({ ...relatorio, extensaoDanosPct: e.target.value })} /></label>
            <label className="campo"><span>Causa provável</span><input value={relatorio.causaProvavel} onChange={(e) => setRelatorio({ ...relatorio, causaProvavel: e.target.value })} /></label>
            <label className="campo"><span>Recomendação</span><input value={relatorio.recomendacao} onChange={(e) => setRelatorio({ ...relatorio, recomendacao: e.target.value })} /></label>
          </div>
          <label className="campo"><span>Observações</span><textarea rows={4} value={relatorio.observacoes} onChange={(e) => setRelatorio({ ...relatorio, observacoes: e.target.value })} /></label>
          <div className="linha">
            <button className="botao botao-sec" onClick={() => fazer({ tipo: 'gravarRelatorio', corpo: { faseCultura: relatorio.faseCultura || null, extensaoDanosPct: relatorio.extensaoDanosPct ? Number(relatorio.extensaoDanosPct) : null, causaProvavel: relatorio.causaProvavel || null, observacoes: relatorio.observacoes || null, recomendacao: relatorio.recomendacao || null } })}>Gravar rascunho</button>
            <button className="botao" onClick={() => fazer({ tipo: 'enviarRelatorio' })}>Enviar relatório</button>
          </div>
        </Bloco>
      </>}</Conteudo>
    </div>
  )
}

export function Sincronizacao() {
  const fila = useFila()
  const s = usePedido((sig) => campo.sincronizacao({ signal: sig }), [])
  const [msg, setMsg] = useState('')
  const [online, setOnline] = useState(typeof navigator === 'undefined' ? true : navigator.onLine)
  useEffect(() => {
    const on = () => setOnline(true), off = () => setOnline(false)
    window.addEventListener('online', on); window.addEventListener('offline', off)
    return () => { window.removeEventListener('online', on); window.removeEventListener('offline', off) }
  }, [])
  async function reenviar() {
    setMsg('')
    const r = await filaCampo.reenviarPendentes()
    setMsg(`${plural(r.enviadas, 'enviada', 'enviadas')}, ${plural(r.falharam, 'por enviar', 'por enviar')}.`); s.recarregar(); dadosMudaram()
  }
  return (
    <div className="pilha-g">
      <Bloco>
        <Cabecalho kicker={online ? 'COM LIGAÇÃO' : 'SEM LIGAÇÃO'} titulo={`${plural(fila.length, 'operação', 'operações')} neste aparelho`} accoes={<button className="botao" disabled={!online || fila.length === 0} onClick={reenviar}>Reenviar agora</button>}>
          Cada operação guarda a sua chave: reenviar nunca duplica no servidor.
        </Cabecalho>
        {msg && <p role="status">{msg}</p>}
        {fila.length === 0 ? <Vazio titulo="Tudo enviado" /> : <ol className="pilha">{fila.map((i) => <li key={i.id} className="bloco">
          <div className="linha"><strong>{ROTULO_OPERACAO[i.tipo]}</strong><Etiqueta estado={i.estado === 'rejeitada' ? 'Rejeitada' : i.estado === 'a-enviar' ? 'EmCurso' : 'Pendente'} nome={i.estado === 'rejeitada' ? 'Recusada' : i.estado === 'a-enviar' ? 'A enviar' : 'Por enviar'} /><small className="secundario">{dataHora(i.criadaEm)} · {plural(i.tentativas, 'tentativa', 'tentativas')}</small></div>
          {i.erro && <p className="secundario pequeno">{i.erro}</p>}
          <div className="linha">
            <button className="botao-texto" disabled={!online} onClick={() => { void filaCampo.tentar(i).then(() => dadosMudaram()) }}>Tentar este</button>
            {i.estado === 'rejeitada' && <button className="botao-texto" onClick={() => filaCampo.repor(i.id)}>Repor na fila</button>}
            <button className="botao-texto" onClick={() => { if (window.confirm('Descartar esta operação? Não será enviada.')) void filaCampo.descartar(i.id) }}>Descartar</button>
          </div>
        </li>)}</ol>}
      </Bloco>
      <Conteudo pedido={s}>{(x) => <Bloco><Cabecalho titulo="No servidor" /><Campos itens={[['Hora do servidor', dataHora(x.agoraServidor)], ['Missões activas', numero(x.missoesActivas ?? 0)], ['Rascunhos por enviar', numero(x.rascunhosPorEnviar ?? 0)], ['Operações registadas', `${numero(x.operacoesConcluidas ?? 0)} de ${numero(x.operacoesRegistadas ?? 0)}`], ['Última operação', dataHora(x.ultimaOperacao)], ['Chaves válidas durante', plural(x.idempotenciaDias ?? 0, 'dia', 'dias')]]} /></Bloco>}</Conteudo>
    </div>
  )
}
