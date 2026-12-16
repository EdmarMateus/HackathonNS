import { useState } from 'react'
import { Link } from 'react-router'
import { api } from '../../api'
import type { Apolice, Estacao, Evento, Explicacao } from '../../api/tipos'
import { Conteudo } from '../../componentes/Estados'
import { BadgeDecisao, BadgeFase } from '../../componentes/EstadoBadge'
import { Formula, MensagemSimples } from '../../componentes/Texto'
import { GraficoAcumulado } from '../../componentes/GraficoAcumulado'
import { Pluviometro } from '../../componentes/Pluviometro'
import { Icone } from '../../componentes/Icone'
import { usePedido, usePolling } from '../../hooks/usePedido'
import { dadosMudaram } from '../../estado/dados'
import { aoa, data, dataHora, mm, percentagem } from '../../dominio/formato'
import { qualidadePorEstacao } from '../../dominio/indicadores'
import { useCarteira } from './useCarteira'

function lerPayload(e: Evento): { mm?: number; data?: string; estacaoId?: string } {
  try { const p = JSON.parse(e.payloadJson); return { mm: p.milimetros ?? p.Milimetros, data: p.data ?? p.Data, estacaoId: p.estacaoId ?? p.EstacaoId } } catch { return {} }
}

/** Feed INAMET/GGPEN em tempo real e cálculo passo a passo por apólice. */
export function Eventos() {
  const eventos = usePedido<Evento[]>((signal) => api.eventos(50, { signal }), [])
  const apolices = usePedido<Apolice[]>((signal) => api.apolices(undefined, { signal }), [])
  const estacoes = usePedido<Estacao[]>((signal) => api.estacoes({ signal }), [])
  const [ultimo, setUltimo] = useState<string | null>(null)
  const [escolhida, setEscolhida] = useState('')
  // Polling 4 s com a página visível: quando chega um evento novo, todos os ecrãs recarregam.
  usePolling(async (signal) => {
    const l = await api.eventos(1, { signal })
    const id = l[0]?.id ?? null
    if (ultimo !== null && id !== ultimo) dadosMudaram()
    setUltimo(id)
  }, 4000)
  const vigor = (apolices.dados ?? []).filter((a) => a.estado === 'Activa' || a.estado === 'Encerrada')
  const alvo = escolhida || vigor[0]?.id || ''

  return (
    <div className="pilha-g">
      <Conteudo pedido={eventos}>{(l) => {
        const recente = l[0]
        const p = recente ? lerPayload(recente) : {}
        const estacao = estacoes.dados?.find((s) => s.id === p.estacaoId)
        return <section className="nossa-hero-financeiro"><div><p className="pagina-kicker">EVENTO MAIS RECENTE</p><h2>{recente ? recente.tipo === 'AlertaSeca' ? 'Alerta de seca recebido' : 'Chuva diária registada' : 'À espera de eventos climáticos'}</h2><p>{estacao?.nome ?? 'Fonte INAMET'}{p.data ? ` · ${data(p.data)}` : ''} · INAMET mede; GGPEN apenas alerta.</p></div><span className="nossa-hero-valor">{p.mm != null ? mm(p.mm) : '—'}</span></section>
      }}</Conteudo>
      <section className="bloco" aria-labelledby="t-feed" aria-live="polite">
        <h2 id="t-feed"><span className="ao-vivo" aria-hidden="true" /> Feed em tempo real</h2>
        <Conteudo pedido={eventos} vazio={(l) => (l.length === 0 ? <p className="secundario">Sem eventos. Use a consola demo: “Avançar 10 dias de chuva”.</p> : null)}>
          {(l) => (
            <div className="tabela-rolar" role="region" aria-label="Eventos recebidos" tabIndex={0}>
              <table className="tabela">
                <thead><tr><th scope="col">Recebido</th><th scope="col">Fonte</th><th scope="col">Tipo</th><th scope="col">Estação / província</th><th scope="col">Dia</th><th scope="col" className="num">mm</th><th scope="col" className="num">Apólices afectadas</th></tr></thead>
                <tbody>{l.slice(0, 25).map((e) => {
                  const p = lerPayload(e)
                  const est = estacoes.dados?.find((s) => s.id === p.estacaoId)
                  const afectadas = vigor.filter((a) => (p.estacaoId ? a.estacaoId === p.estacaoId : true)).length
                  return (
                    <tr key={e.id}>
                      <td>{dataHora(e.recebidoEm)}</td>
                      <td>{e.fonte === 'Ggpen' ? <span className="badge badge-milho"><Icone nome="aviso" tamanho={14} />GGPEN · só aviso</span> : <span className="badge badge-chuva"><Icone nome="chuva" tamanho={14} />{e.fonte === 'Simulada' ? 'Simulada' : 'INAMET'}</span>}</td>
                      <td>{e.tipo === 'AlertaSeca' ? 'Alerta de seca' : 'Chuva diária'}</td>
                      <td>{est?.nome ?? e.descricao.split(':')[0]}</td>
                      <td>{p.data ? data(p.data) : '—'}</td>
                      <td className="num">{p.mm != null ? mm(p.mm) : '—'}</td>
                      <td className="num">{e.tipo === 'AlertaSeca' ? 'avisadas, sem cálculo' : afectadas}</td>
                    </tr>
                  )
                })}</tbody>
              </table>
            </div>
          )}
        </Conteudo>
      </section>

      <section className="pilha" aria-labelledby="t-calc">
        <div className="linha entre">
          <h2 id="t-calc">Cálculo por apólice</h2>
          {vigor.length > 0 && <label className="linha">Apólice <select value={alvo} onChange={(e) => setEscolhida(e.target.value)}>{vigor.map((a) => <option key={a.id} value={a.id}>{a.numero} · {a.estadoNome}</option>)}</select></label>}
        </div>
        {alvo ? <CalculoApolice id={alvo} /> : <p className="secundario">Sem apólices em vigor.</p>}
      </section>
    </div>
  )
}

export function CalculoApolice({ id, semLigacoes }: { id: string; semLigacoes?: boolean }) {
  const e = usePedido<Explicacao>((signal) => api.explicacao(id, { signal }), [id])
  return (
    <Conteudo pedido={e}>
      {(x) => (
        <div className="pilha">
          <div className="bloco pilha">
            <p className="linha"><strong>{x.apolice.numero}</strong> <BadgeDecisao estado={x.decisao.estado} /> <span className="secundario">capital {aoa(x.apolice.capital)} · {x.estacao?.nome}</span></p>
            <MensagemSimples icone={x.decisao.estado === 'ComIndemnizacao' ? 'moeda' : 'info'} tom={x.decisao.estado === 'Suspensa' ? 'laterite' : 'chuva'}><p><strong>{x.decisao.estado === 'ComIndemnizacao' ? 'Porque paga: ' : x.decisao.estado === 'SemIndemnizacao' ? 'Porque não paga: ' : ''}{x.decisao.titulo}.</strong> {x.decisao.mensagem}</p></MensagemSimples>
          </div>
          {x.fases.map((f) => (
            <article key={f.faseId} className="bloco pilha">
              <div className="linha entre"><h3>{f.nome}</h3><BadgeFase estado={f.estado} /></div>
              <div className="calculo-grelha">
                <Pluviometro milimetros={f.diasComDados ? f.acumuladoMm : null} gatilhoMm={f.gatilhoMm} saidaMm={f.saidaMm} capital={x.apolice.capital} pesoCapital={f.pesoCapital} estado={f.estado} valorApi={f.valorCalculado} />
                <div className="pilha">
                  <table className="tabela tabela-indicadores"><tbody>
                    <tr><th scope="row">Janela</th><td>{data(f.dataInicio)} a {data(f.dataFim)}</td></tr>
                    <tr><th scope="row">Dias com dados</th><td className="num">{f.diasComDados} de {f.diasJanela} ({percentagem(f.diasComDados / f.diasJanela)})</td></tr>
                    <tr><th scope="row">Acumulado</th><td className="num">{mm(f.acumuladoMm)}</td></tr>
                    <tr><th scope="row">Gatilho / saída</th><td className="num">{mm(f.gatilhoMm)} / {mm(f.saidaMm)}</td></tr>
                    <tr><th scope="row">Severidade</th><td className="num">{f.severidade != null ? percentagem(f.severidade) : 'sem valor (dados insuficientes)'}</td></tr>
                    <tr><th scope="row">Peso</th><td className="num">{percentagem(f.pesoCapital)}</td></tr>
                    <tr><th scope="row">Valor</th><td className="num">{f.valorCalculado != null ? aoa(f.valorCalculado) : f.estado === 'EmObservacao' ? 'provisório, fase aberta' : 'suspenso'}</td></tr>
                  </tbody></table>
                  <Formula titulo="Passos" formula="Severidade = (G − P) ÷ (G − S); Valor = Capital × Peso × Severidade" passos={f.passos} />
                </div>
              </div>
              <GraficoAcumulado fase={f} />
            </article>
          ))}
          {x.decisao.passos.length > 0 && <div className="bloco"><Formula titulo="Decisão da apólice" passos={x.decisao.passos} /></div>}
          {!semLigacoes && <p><Link to="/nossa/indemnizacoes">Ir para indemnizações e pagamentos</Link></p>}
        </div>
      )}
    </Conteudo>
  )
}

export function ClimaDados() {
  const c = useCarteira()
  const estacoes = usePedido<Estacao[]>((signal) => api.estacoes({ signal }), [])
  const [fase, setFase] = useState('')
  return (
    <div className="pilha-g nossa-pagina">
      <Conteudo pedido={c}>
        {(d) => {
          const q = qualidadePorEstacao(d.explicacoes)
          const fases = d.explicacoes.flatMap((e) => e.fases.map((f) => ({ chave: `${e.apolice.numero}|${f.faseId}`, rotulo: `${e.estacao?.nome} · ${f.nome} (${e.apolice.numero})`, f })))
          const sel = fases.find((x) => x.chave === fase) ?? fases[0]
          const janelas = fases.map((x) => x.f)
          const diasPossiveis = janelas.reduce((s, f) => s + f.diasJanela, 0)
          const diasCobertos = janelas.reduce((s, f) => s + f.diasComDados, 0)
          const suspensas = janelas.filter((f) => f.estado === 'SuspensaDadosInsuficientes').length
          return (
            <>
              <section className="nossa-clima-metricas"><article><span>Fontes activas</span><strong>{estacoes.dados?.length ?? 0}</strong><small>Estações registadas</small></article><article><span>Janelas suspensas</span><strong>{suspensas}</strong><small>Dados insuficientes</small></article><article><span>Qualidade média</span><strong>{diasPossiveis ? percentagem(diasCobertos / diasPossiveis) : 'n/d'}</strong><small>{diasCobertos} dias com dados</small></article></section>
              <section className="bloco" aria-labelledby="t-est">
                <h2 id="t-est">Estações</h2>
                <div className="tabela-rolar" role="region" aria-label="Estações" tabIndex={0}>
                  <table className="tabela">
                    <thead><tr><th scope="col">Estação</th><th scope="col">Província</th><th scope="col">Fonte</th><th scope="col">Última leitura</th><th scope="col" className="num">Dias com dados / dias da janela</th><th scope="col" className="num">Janelas bloqueadas</th></tr></thead>
                    <tbody>{(estacoes.dados ?? []).map((s) => {
                      const x = q.find((y) => y.estacaoId === s.id)
                      return <tr key={s.id}><td>{s.nome}</td><td>{s.provinciaNome}</td><td>{s.fonte === 'Inamet' ? 'INAMET' : s.fonte}</td><td>{x?.ultimaLeitura ? data(x.ultimaLeitura) : <span className="secundario">sem apólices a usar</span>}</td><td className="num">{x ? `${x.diasComDados} / ${x.diasJanela}` : '—'}</td><td className="num">{x?.janelasBloqueadas ? <span className="aviso-texto"><Icone nome="pausa" tamanho={16} /> {x.janelasBloqueadas}</span> : 0}</td></tr>
                    })}</tbody>
                  </table>
                </div>
              </section>
              {sel && (
                <section className="bloco pilha" aria-labelledby="t-leit">
                  <div className="linha entre"><h2 id="t-leit">Leituras por janela</h2><label className="linha">Janela <select value={sel.chave} onChange={(e) => setFase(e.target.value)}>{fases.map((x) => <option key={x.chave} value={x.chave}>{x.rotulo}</option>)}</select></label></div>
                  <p className="linha"><BadgeFase estado={sel.f.estado} /> <span>{sel.f.diasComDados} de {sel.f.diasJanela} dias com dados</span></p>
                  <GraficoAcumulado fase={sel.f} />
                </section>
              )}
            </>
          )
        }}
      </Conteudo>
    </div>
  )
}
