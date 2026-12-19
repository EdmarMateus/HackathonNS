/** N06: vistoria presencial de uma proposta aceite — enviar o inspector, acompanhar a visita, rever o relatório ou recusar. */
import { useEffect, useState, type ReactNode } from 'react'
import { staff } from '../../api/servicos'
import { usePedido } from '../../hooks/usePedido'
import { Conteudo } from '../../componentes/Estados'
import { dadosMudaram } from '../../estado/dados'
import { aoa, Bloco, Cabecalho, Campos, data, dataHora, Etiqueta, mensagemDeErro } from '../kit'

const hoje = () => new Date().toLocaleDateString('en-CA') // AAAA-MM-DD na hora local

export function VistoriaProposta({ propostaId, titulo, onFechar }: { propostaId: string; titulo?: string; onFechar: () => void }) {
  const p = usePedido((s) => staff.proposta(propostaId, { signal: s }), [propostaId])
  const [erro, setErro] = useState('')
  const [ocupado, setOcupado] = useState(false)
  async function correr(f: () => Promise<unknown>) {
    setErro(''); setOcupado(true)
    try { await f(); dadosMudaram(); return true } catch (x) { setErro(mensagemDeErro(x)); return false } finally { setOcupado(false) }
  }
  return (
    <Bloco>
      <Conteudo pedido={p}>{(d) => {
        const accoes = new Set((d.proximasAccoes ?? []).map((a) => a.accao))
        const v = d.vistoria
        return <div className="pilha">
          <Cabecalho kicker={`PROPOSTA ${d.referencia ?? ''}`} titulo={titulo ?? 'Vistoria à fazenda'} accoes={<button className="botao-texto" onClick={onFechar}>Fechar</button>} />
          <Campos itens={[
            ['Proposta', <Etiqueta estado={d.estado} nome={d.estadoNome} />], ['Confirmada pelo agricultor', dataHora(d.condicoesAceitesEm)], ['Capital', aoa(d.capital ?? 0)], ['Cultura e campanha', `${d.cultura ?? '—'} · ${d.campanha ?? '—'}`],
            ['Vistoria', v ? <Etiqueta estado={v.estado} nome={v.estadoNome} /> : '—'], ['Inspector', v?.inspectorNome ?? '—'], ['Prazo', data(v?.dataLimite)], ['Data da visita', dataHora(v?.dataVisita)],
          ]} />
          {d.motivoRecusa && <p className="estado estado-erro">Motivo da recusa: {d.motivoRecusa}</p>}
          {accoes.has('atribuirVistoria') && <EnviarInspector ocupado={ocupado} onEnviar={(b) => correr(() => staff.atribuirVistoria(propostaId, b))} />}
          {v?.missaoId && <RelatorioVistoria missaoId={v.missaoId} ocupado={ocupado} porRever={v.estado === 'EmAnalise' && d.estado === 'Aceite'} onRever={(decisao, texto) => correr(() => staff.revisaoRelatorio(v.missaoId!, { decisao, texto: texto || null }))} />}
          {accoes.has('recusar') && <Recusar ocupado={ocupado} onRecusar={(motivo) => correr(() => staff.recusarProposta(propostaId, motivo))} />}
          {erro && <p className="estado estado-erro" role="alert">{erro}</p>}
        </div>
      }}</Conteudo>
    </Bloco>
  )
}

function EnviarInspector({ ocupado, onEnviar }: { ocupado: boolean; onEnviar: (b: { inspectorId: string; dataLimite: string; instrucoes: string | null }) => void }) {
  const inspectores = usePedido((s) => staff.inspectores({ signal: s }), [])
  const [f, setF] = useState({ inspectorId: '', dataLimite: '', instrucoes: '' })
  return <form className="pilha" onSubmit={(e) => { e.preventDefault(); onEnviar({ ...f, instrucoes: f.instrucoes.trim() || null }) }}>
    <h3>Enviar um inspector à fazenda</h3>
    <p className="secundario">O inspector marca a visita com o agricultor e valida os dados na fazenda. Só depois o prémio pode ser pago.</p>
    <div className="duas-colunas">
      <label className="campo"><span>Inspector</span><select required disabled={inspectores.aCarregar} value={f.inspectorId} onChange={(e) => setF({ ...f, inspectorId: e.target.value })}>
        <option value="">{inspectores.aCarregar ? 'A carregar inspectores…' : inspectores.dados?.length ? 'Escolha um inspector…' : 'Sem inspectores activos'}</option>
        {(inspectores.dados ?? []).map((u) => <option key={u.id} value={u.id}>{u.nomeCompleto}</option>)}
      </select></label>
      <label className="campo"><span>Visitar até</span><input required type="date" min={hoje()} value={f.dataLimite} onChange={(e) => setF({ ...f, dataLimite: e.target.value })} /></label>
    </div>
    <label className="campo"><span>Instruções (opcional)</span><textarea rows={2} maxLength={2000} value={f.instrucoes} placeholder="Por omissão: confirmar localização, área, cultura e dados declarados." onChange={(e) => setF({ ...f, instrucoes: e.target.value })} /></label>
    {inspectores.erro && <p className="estado estado-erro" role="alert">{inspectores.erro}</p>}
    <div className="linha"><button className="botao" disabled={ocupado || !f.inspectorId || !f.dataLimite}>{ocupado ? 'A enviar…' : 'Enviar inspector'}</button></div>
  </form>
}

function RelatorioVistoria({ missaoId, porRever, ocupado, onRever }: { missaoId: string; porRever: boolean; ocupado: boolean; onRever: (decisao: 'Aprovar' | 'PedirComplemento', texto: string) => void }) {
  const r = usePedido((s) => staff.relatorioMissao(missaoId, { signal: s }), [missaoId])
  const fotos = usePedido((s) => staff.evidenciasMissao(missaoId, { signal: s }), [missaoId])
  const [texto, setTexto] = useState('')
  const ultimo = r.dados?.versoes?.at(-1)
  if (r.erro) return <p className="estado estado-erro" role="alert">{r.erro}</p>
  if (!ultimo) return null
  return <section className="pilha">
    <h3>Relatório do inspector</h3>
    <p className="secundario">{ultimo.enviadoPor} · {dataHora(ultimo.enviadoEm)} · versão {ultimo.versao}</p>
    <p>{ultimo.observacoes}</p>
    <Campos itens={[...(ultimo.dadosConfirmados != null ? [['Os dados conferem?', <Etiqueta estado={ultimo.dadosConfirmados ? 'Confirmado' : 'Rejeitado'} nome={ultimo.dadosConfirmados ? 'Validados pelo inspector' : 'Não conferem'} />] as [string, ReactNode]] : []), ['Fase da cultura', ultimo.faseCultura ?? '—'], ['Recomendação', ultimo.recomendacao ?? '—']]} />
    {(fotos.dados?.length ?? 0) > 0 && <div className="linha">{fotos.dados!.map((a) => <Foto key={a.id} missaoId={missaoId} anexoId={a.id!} legenda={a.legenda ?? a.nomeFicheiro ?? 'Fotografia da visita'} />)}</div>}
    {porRever && <>
      {ultimo.dadosConfirmados === false && <p className="estado estado-aviso">O inspector não validou os dados. Peça um complemento ou recuse a proposta.</p>}
      <label className="campo"><span>O que falta (só para pedir complemento)</span><input maxLength={2000} value={texto} onChange={(e) => setTexto(e.target.value)} /></label>
      <div className="linha">
        {ultimo.dadosConfirmados !== false && <button className="botao" disabled={ocupado} onClick={() => onRever('Aprovar', '')}>Aprovar vistoria</button>}
        <button className="botao botao-sec" disabled={ocupado || texto.trim().length < 5} onClick={() => onRever('PedirComplemento', texto.trim())}>Pedir complemento</button>
      </div>
    </>}
  </section>
}

function Foto({ missaoId, anexoId, legenda }: { missaoId: string; anexoId: string; legenda: string }) {
  const [url, setUrl] = useState('')
  useEffect(() => {
    const c = new AbortController()
    let criado = ''
    staff.conteudoEvidencia(missaoId, anexoId, { signal: c.signal }).then((b) => { if (!c.signal.aborted) { criado = URL.createObjectURL(b); setUrl(criado) } }).catch(() => { /* fica só a legenda */ })
    return () => { c.abort(); if (criado) URL.revokeObjectURL(criado) }
  }, [missaoId, anexoId])
  return <figure>{url && <a href={url} target="_blank" rel="noreferrer"><img src={url} alt={legenda} height={120} /></a>}<figcaption className="secundario pequeno">{legenda}</figcaption></figure>
}

function Recusar({ ocupado, onRecusar }: { ocupado: boolean; onRecusar: (motivo: string) => void }) {
  const [motivo, setMotivo] = useState('')
  return <details><summary>Recusar a proposta</summary><div className="pilha">
    <label className="campo"><span>Motivo (o agricultor vai lê-lo)</span><input maxLength={500} value={motivo} onChange={(e) => setMotivo(e.target.value)} /></label>
    <div className="linha"><button className="botao botao-perigo" disabled={ocupado || motivo.trim().length < 5} onClick={() => onRecusar(motivo.trim())}>Recusar proposta</button></div>
  </div></details>
}
