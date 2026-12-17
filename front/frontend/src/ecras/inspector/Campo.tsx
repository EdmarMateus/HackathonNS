/** I01 o meu trabalho, I02 missão (proposta de visita, preparação, check-in, fotografias, relatório), I08 sincronização. Escritas passam pela fila offline. */
import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router'
import { campo } from '../../api/servicos'
import { usePedido } from '../../hooks/usePedido'
import { Conteudo, Vazio } from '../../componentes/Estados'
import { Icone } from '../../componentes/Icone'
import { dadosMudaram } from '../../estado/dados'
import { filaCampo, ROTULO_OPERACAO, validarEvidencia, type ItemFila, type OperacaoCampo } from '../../campo/fila'
import { Bloco, Cabecalho, Campos, data, dataHora, Etiqueta, mensagemDeErro, Metricas, numero, plural } from '../kit'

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
      <Conteudo pedido={d}>{(x) => <>
        <Metricas itens={[
          { rotulo: 'Missões atribuídas', valor: numero(x.missoesAtribuidas ?? 0) },
          { rotulo: 'Visitas agendadas', valor: numero(x.visitasAgendadas ?? 0), nota: x.proximaVisita ? `próxima ${dataHora(x.proximaVisita.dataProposta)}` : undefined },
          { rotulo: 'Relatórios por enviar', valor: numero(x.rascunhosPorEnviar ?? 0) },
        ]} />
        {(x.proximasTarefas?.length ?? 0) > 0 && <Bloco><Cabecalho kicker="A FAZER" titulo="Próximas tarefas" /><ol className="pilha">{x.proximasTarefas!.map((t) => <li key={`${t.missaoId}-${t.tarefa}`}><Link className="ligacao-alvo" to={`/inspector/missoes/${t.missaoId}`}><strong>{t.referencia}</strong></Link> · {t.tarefa}{t.prazo && <small className="secundario"> · até {data(t.prazo)}</small>}</li>)}</ol></Bloco>}
        <Bloco>
          <Cabecalho kicker="MISSÕES" titulo="As minhas missões" />
          {(x.atribuidas?.length ?? 0) === 0 ? <Vazio titulo="Sem missões atribuídas" /> : <ul className="pilha">{x.atribuidas!.map((m) => <li key={m.id} className="linha">
            <Link className="ligacao-alvo" to={`/inspector/missoes/${m.id}`}><strong>{m.referencia}</strong></Link><span>{m.fazendaNome} · {m.parcelaNome} · {m.provincia}</span>{m.prioritaria && <Etiqueta estado="Alta" nome="Prioritária" />}<Etiqueta estado={m.estado} /><small className="secundario">prazo {data(m.dataLimite)}</small>
          </li>)}</ul>}
        </Bloco>
      </>}</Conteudo>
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
          <Cabecalho kicker={x.referencia ?? undefined} titulo={`${x.parcela?.nomeFazenda ?? ''} · ${x.parcela?.nomeParcela ?? ''}`} accoes={<Etiqueta estado={x.estado} />}>{x.tipo === 'VistoriaDeParcela' ? 'Vistoria de parcela' : 'Verificação de evento'} · prazo {data(x.dataLimite)}</Cabecalho>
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
