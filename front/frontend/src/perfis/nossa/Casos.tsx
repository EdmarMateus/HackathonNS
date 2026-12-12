import { useState } from 'react'
import { Link, useParams } from 'react-router'
import { api, ApiErro } from '../../api'
import type { Caso, EstadoCaso, IndemnizacaoDetalhe, Prioridade, TipoCaso } from '../../api/tipos'
import { Conteudo, NaoDisponivel } from '../../componentes/Estados'
import { BadgeCaso, BadgeIndemnizacao, BadgePrioridade } from '../../componentes/EstadoBadge'
import { Icone } from '../../componentes/Icone'
import { FaixaPagamentoSimulado } from '../../componentes/Global'
import { LinhaDoTempo } from '../../componentes/LinhaDoTempo'
import { ValorMonetario } from '../../componentes/Texto'
import { usePedido } from '../../hooks/usePedido'
import { dadosMudaram, mostrarToast } from '../../estado/dados'
import { aoa, dataHora } from '../../dominio/formato'
import { CalculoApolice } from './Eventos'
import { IndemnizacoesServidor } from './Carteira'

const TIPOS: [TipoCaso | '', string][] = [['', 'Todos os tipos'], ['AutorizarIndemnizacao', 'Autorizar indemnização'], ['ReclamacaoAgricultor', 'Reclamação'], ['QualidadeDados', 'Qualidade dos dados'], ['Vistoria', 'Vistoria']]
const ESTADOS: [EstadoCaso | '', string][] = [['', 'Todos os estados'], ['Aberto', 'Aberto'], ['EmAnalise', 'Em análise'], ['AguardaAgricultor', 'Aguarda resposta'], ['Decidido', 'Decidido'], ['Fechado', 'Fechado']]
const PRIORIDADES: [Prioridade | '', string][] = [['', 'Todas'], ['Alta', 'Alta'], ['Media', 'Média'], ['Baixa', 'Baixa']]

export function Casos() {
  const [f, setF] = useState<{ tipo: TipoCaso | ''; estado: EstadoCaso | ''; prioridade: Prioridade | '' }>({ tipo: '', estado: '', prioridade: '' })
  const casos = usePedido<Caso[]>((signal) => api.casos({ tipo: f.tipo || undefined, estado: f.estado || undefined, prioridade: f.prioridade || undefined }, { signal }), [f])
  if (!api.disponivel('casos')) return <div className="pilha-g"><h1>Casos</h1><NaoDisponivel funcao="A fila de casos" /></div>
  return (
    <div className="pilha-g">
      <h1>Casos</h1>
      <div className="filtros" role="group" aria-label="Filtros">
        <label>Tipo<select value={f.tipo} onChange={(e) => setF({ ...f, tipo: e.target.value as TipoCaso })}>{TIPOS.map(([v, n]) => <option key={v} value={v}>{n}</option>)}</select></label>
        <label>Estado<select value={f.estado} onChange={(e) => setF({ ...f, estado: e.target.value as EstadoCaso })}>{ESTADOS.map(([v, n]) => <option key={v} value={v}>{n}</option>)}</select></label>
        <label>Prioridade<select value={f.prioridade} onChange={(e) => setF({ ...f, prioridade: e.target.value as Prioridade })}>{PRIORIDADES.map(([v, n]) => <option key={v} value={v}>{n}</option>)}</select></label>
      </div>
      <Conteudo pedido={casos} vazio={(l) => (l.length === 0 ? <p className="secundario">Sem casos com estes filtros.</p> : null)}>
        {(l) => (
          <div className="tabela-rolar" role="region" aria-label="Fila de casos (desloque para o lado)" tabIndex={0}>
            <table className="tabela">
              <thead><tr><th scope="col">Protocolo</th><th scope="col">Tipo</th><th scope="col">Assunto</th><th scope="col">Agricultor</th><th scope="col">Prioridade</th><th scope="col">Estado</th><th scope="col">Actualizado</th></tr></thead>
              <tbody>{l.map((c) => (
                <tr key={c.id}><td><Link to={`/nossa/casos/${c.id}`}>{c.protocolo}</Link></td><td>{c.tipoNome}</td><td>{c.titulo}</td><td>{c.agricultorNome}{c.numeroApolice ? <span className="secundario pequeno"><br />{c.numeroApolice}</span> : null}</td><td><BadgePrioridade prioridade={c.prioridade} /></td><td><BadgeCaso estado={c.estado} /></td><td>{dataHora(c.actualizadoEm)}</td></tr>
              ))}</tbody>
            </table>
          </div>
        )}
      </Conteudo>
    </div>
  )
}

export function CasoDetalhe() {
  const { id = '' } = useParams()
  const caso = usePedido<Caso | null>((signal) => api.caso(id, { signal }), [id])
  const [decisao, setDecisao] = useState('')
  const [motivo, setMotivo] = useState('')
  const [msg, setMsg] = useState({ texto: '', visivel: true })
  const [erro, setErro] = useState('')
  const [aEnviar, setAEnviar] = useState(false)

  return (
    <div className="pilha-g">
      <p><Link to="/nossa/casos"><Icone nome="voltar" tamanho={16} /> Fila de casos</Link></p>
      <Conteudo pedido={caso} vazio={(c) => (c ? null : <p>Caso não encontrado.</p>)}>
        {(c) => {
          const k = c!
          const escolhida = k.decisoesPossiveis.find((d) => d.codigo === decisao)
          const decidir = async () => {
            if (!escolhida) return
            if (escolhida.exigeMotivo && !motivo.trim()) { setErro('Esta decisão precisa de um motivo. O agricultor vai lê-lo.'); return }
            setAEnviar(true); setErro('')
            try { await api.decidirCaso(k.id, escolhida.codigo, motivo.trim() || null); setDecisao(''); setMotivo(''); dadosMudaram(); mostrarToast({ titulo: `Decisão registada: ${escolhida.nome}`, tom: 'folha' }) } catch (x) { setErro(x instanceof ApiErro ? x.message : 'A decisão não foi registada.') } finally { setAEnviar(false) }
          }
          const enviarMsg = async () => {
            if (!msg.texto.trim()) return
            try { await api.mensagemCaso(k.id, msg.texto.trim(), 'NOSSA', msg.visivel); setMsg({ texto: '', visivel: true }); dadosMudaram() } catch (x) { setErro(x instanceof ApiErro ? x.message : 'A mensagem não foi enviada.') }
          }
          return (
            <>
              <header className="pilha">
                <h1>Caso {k.protocolo}</h1>
                <p className="linha"><BadgeCaso estado={k.estado} /><BadgePrioridade prioridade={k.prioridade} /><span className="secundario">{k.tipoNome} · aberto {dataHora(k.criadoEm)}</span></p>
                <p><strong>{k.titulo}</strong></p>
                <p className="secundario">Agricultor: {k.agricultorNome}{k.numeroApolice ? ` · apólice ${k.numeroApolice}` : ''}</p>
              </header>
              <section className="bloco pilha" aria-labelledby="t-dec">
                <h2 id="t-dec">Decisão</h2>
                {k.decisao ? <p><Icone nome="balanca" tamanho={18} /> <strong>{k.decisao.nome}</strong> por {k.decisao.por}, {dataHora(k.decisao.quando)}. {k.decisao.motivo}</p> : <p className="secundario">Ainda sem decisão.</p>}
                {k.estado !== 'Fechado' && (
                  <fieldset className="pilha">
                    <legend>Decidir</legend>
                    <div className="opcoes-decisao">{k.decisoesPossiveis.map((d) => <label key={d.codigo} className="caixa"><input type="radio" name="decisao" value={d.codigo} checked={decisao === d.codigo} onChange={() => setDecisao(d.codigo)} /> <span>{d.nome}{d.exigeMotivo ? <span className="secundario"> (motivo obrigatório)</span> : ''}</span></label>)}</div>
                    {escolhida && <div className="campo"><label htmlFor="motivo">Motivo{escolhida.exigeMotivo ? '' : ' (opcional)'}</label><div className="campo-caixa"><textarea id="motivo" rows={3} value={motivo} onChange={(e) => setMotivo(e.target.value)} /></div><p className="campo-ajuda">O agricultor recebe esta decisão e o motivo.</p></div>}
                    {erro && <p className="erro-texto" role="alert">{erro}</p>}
                    <button className="botao" disabled={!escolhida || aEnviar} onClick={decidir}>{aEnviar ? 'A registar…' : escolhida ? `Confirmar: ${escolhida.nome}` : 'Escolha uma decisão'}</button>
                  </fieldset>
                )}
              </section>
              <section className="bloco pilha" aria-labelledby="t-msg">
                <h2 id="t-msg">Mensagens</h2>
                <ol className="mensagens">{k.mensagens.map((m) => <li key={m.id} className={`msg-${m.autor}`}><p className="pequeno secundario">{m.nome} · {dataHora(m.quando)} · {m.visivelAgricultor ? 'visível ao agricultor' : 'interna'}</p><p>{m.texto}</p></li>)}</ol>
                <div className="campo"><label htmlFor="nova-msg">Nova mensagem</label><div className="campo-caixa"><textarea id="nova-msg" rows={2} value={msg.texto} onChange={(e) => setMsg({ ...msg, texto: e.target.value })} /></div></div>
                <label className="caixa"><input type="checkbox" checked={msg.visivel} onChange={(e) => setMsg({ ...msg, visivel: e.target.checked })} /> <span>Enviar ao agricultor (se desmarcar, fica como nota interna)</span></label>
                <button className="botao botao-sec" onClick={enviarMsg}>Enviar mensagem</button>
              </section>
              {k.apoliceId && <section className="pilha" aria-labelledby="t-ctx"><h2 id="t-ctx">Contexto da apólice, avaliações e evento</h2><CalculoApolice id={k.apoliceId} /><ExplicacaoLinha id={k.apoliceId} /></section>}
            </>
          )
        }}
      </Conteudo>
    </div>
  )
}

function ExplicacaoLinha({ id }: { id: string }) {
  const e = usePedido((signal) => api.explicacao(id, { signal }), [id])
  return <Conteudo pedido={e}>{(x) => <section className="bloco"><h3>Linha do tempo</h3><LinhaDoTempo itens={x.linhaTempo} /></section>}</Conteudo>
}

/** calculado → autorizado → pago simulado; suspensão com motivo. */
export function Indemnizacoes() {
  const lista = usePedido<IndemnizacaoDetalhe[]>((signal) => api.indemnizacoes({ signal }), [])
  const [motivos, setMotivos] = useState<Record<string, string>>({})
  const [ocupado, setOcupado] = useState('')
  if (!api.disponivel('indemnizacoes')) return <IndemnizacoesServidor />
  async function accao(id: string, f: () => Promise<unknown>, ok: string) {
    setOcupado(id)
    try { await f(); dadosMudaram(); mostrarToast({ titulo: ok, tom: 'folha' }) } catch (x) { mostrarToast({ titulo: 'Não concluído', texto: x instanceof ApiErro ? x.message : 'Nada foi alterado.', tom: 'laterite' }) } finally { setOcupado('') }
  }
  return (
    <div className="pilha-g">
      <FaixaPagamentoSimulado />
      <header className="pilha"><h1>Indemnizações e pagamentos</h1><p className="secundario">Calculado → autorizado → pago (simulado). Cada passo é uma decisão separada.</p></header>
      <Conteudo pedido={lista} vazio={(l) => (l.length === 0 ? <p className="secundario">Sem indemnizações calculadas. Avance a chuva do cenário A na consola demo.</p> : null)}>
        {(l) => (
          <div className="tabela-rolar" role="region" aria-label="Indemnizações (desloque para o lado)" tabIndex={0}>
            <table className="tabela">
              <thead><tr><th scope="col">Apólice</th><th scope="col">Agricultor</th><th scope="col" className="num">Valor</th><th scope="col">Estado</th><th scope="col">Calculado</th><th scope="col">Autorizado</th><th scope="col">Pago</th><th scope="col">Acção</th></tr></thead>
              <tbody>{l.map((i) => (
                <tr key={i.id}>
                  <td>{i.numeroApolice}{i.casoId && <><br /><Link className="pequeno" to={`/nossa/casos/${i.casoId}`}>ver caso</Link></>}</td>
                  <td>{i.agricultorNome}</td>
                  <td className="num">{aoa(i.valorCalculado)}</td>
                  <td><BadgeIndemnizacao estado={i.estado} />{i.motivoSuspensao && <p className="pequeno">{i.motivoSuspensao}</p>}</td>
                  <td>{dataHora(i.calculadaEm)}</td>
                  <td>{i.autorizadaEm ? <>{dataHora(i.autorizadaEm)}<br /><span className="pequeno secundario">{i.autorizadaPor}</span></> : '—'}</td>
                  <td>{i.pagaEm ? dataHora(i.pagaEm) : '—'}</td>
                  <td className="accoes">
                    {(i.estado === 'Calculada' || i.estado === 'Suspensa') && <button className="botao" disabled={ocupado === i.id} onClick={() => accao(i.id, () => api.autorizarIndemnizacao(i.id), `Autorizado: ${aoa(i.valorCalculado)}`)}>Autorizar</button>}
                    {i.estado === 'Autorizada' && <button className="botao" disabled={ocupado === i.id} onClick={() => { if (window.confirm(`Confirmar o pagamento simulado de ${aoa(i.valorCalculado)} a ${i.agricultorNome}?`)) void accao(i.id, () => api.pagarIndemnizacaoPorId(i.id), 'Pagamento simulado enviado') }}>Confirmar pagamento simulado</button>}
                    {(i.estado === 'Calculada' || i.estado === 'Autorizada') && (
                      <div className="suspender">
                        <label className="sr-only" htmlFor={`m-${i.id}`}>Motivo da suspensão</label>
                        <input id={`m-${i.id}`} className="entrada-texto" placeholder="Motivo para suspender" value={motivos[i.id] ?? ''} onChange={(e) => setMotivos({ ...motivos, [i.id]: e.target.value })} />
                        <button className="botao botao-sec" disabled={ocupado === i.id || !(motivos[i.id] ?? '').trim()} onClick={() => accao(i.id, () => api.suspenderIndemnizacao(i.id, motivos[i.id]), 'Indemnização suspensa')}>Suspender</button>
                      </div>
                    )}
                    {i.estado === 'PagaSimulada' && <ValorMonetario valor={i.valorCalculado} qualificador="pago" />}
                  </td>
                </tr>
              ))}</tbody>
            </table>
          </div>
        )}
      </Conteudo>
    </div>
  )
}
