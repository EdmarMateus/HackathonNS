import { useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { api, ApiErro } from '../../api'
import type { EstadoApolice, RegistoAuditoria } from '../../api/tipos'
import { Conteudo, NaoDisponivel } from '../../componentes/Estados'
import { BadgeApolice, BadgeIndemnizacao } from '../../componentes/EstadoBadge'
import { FaixaPagamentoSimulado } from '../../componentes/Global'
import { Pluviometro } from '../../componentes/Pluviometro'
import { usePedido } from '../../hooks/usePedido'
import { dadosMudaram, mostrarToast } from '../../estado/dados'
import { aoa, data, dataHora, numero } from '../../dominio/formato'
import { porProvincia } from '../../dominio/indicadores'
import { useCarteira } from './useCarteira'

const ESTADOS: [EstadoApolice | '', string][] = [['', 'Todos'], ['AguardaPagamento', 'A aguardar pagamento'], ['Activa', 'Activas'], ['Encerrada', 'Encerradas'], ['Recusada', 'Recusadas']]

export function Apolices() {
  const [q, setQ] = useSearchParams()
  const estado = (q.get('estado') ?? '') as EstadoApolice | ''
  const c = useCarteira()
  return (
    <div className="pilha-g">
      <h1>Propostas e apólices</h1>
      <div className="filtros" role="group" aria-label="Filtros"><label>Estado<select value={estado} onChange={(e) => setQ(e.target.value ? { estado: e.target.value } : {})}>{ESTADOS.map(([v, n]) => <option key={v} value={v}>{n}</option>)}</select></label></div>
      <Conteudo pedido={c}>
        {(d) => {
          const lista = d.apolices.filter((a) => !estado || a.estado === estado)
          return lista.length === 0 ? <p className="secundario">Sem apólices neste estado.</p> : (
            <div className="tabela-rolar" role="region" aria-label="Apólices (desloque para o lado)" tabIndex={0}>
              <table className="tabela">
                <caption className="sr-only">{lista.length} apólices</caption>
                <thead><tr><th scope="col">Número</th><th scope="col">Agricultor</th><th scope="col">Província</th><th scope="col">Estado</th><th scope="col" className="num">Capital</th><th scope="col" className="num">Prémio</th><th scope="col">Chuva da fase actual</th><th scope="col">Motivo da recusa</th></tr></thead>
                <tbody>{lista.map((a) => {
                  const p = d.parcelas.find((x) => x.id === a.parcelaId)
                  const f = d.fazendas.find((x) => x.id === p?.fazendaId)
                  const ag = d.agricultores.find((x) => x.id === f?.agricultorId)
                  const e = d.explicacoes.find((x) => x.apolice.id === a.id)
                  const fase = e?.fases.find((x) => x.estado === 'EmObservacao') ?? e?.fases.at(-1)
                  return (
                    <tr key={a.id}>
                      <td>{a.numero}<br /><span className="pequeno secundario">adesão {data(a.dataAdesao)}</span></td>
                      <td>{ag?.nome ?? '—'}</td><td>{f?.localizacao.provinciaNome ?? '—'}</td>
                      <td><BadgeApolice estado={a.estado} /></td>
                      <td className="num">{aoa(a.capital, { casas: false })}</td><td className="num">{aoa(a.premioTotal)}</td>
                      <td>{fase ? <span className="linha mini-pluvio"><Pluviometro mini milimetros={fase.diasComDados ? fase.acumuladoMm : null} gatilhoMm={fase.gatilhoMm} saidaMm={fase.saidaMm} estado={fase.estado} /><span className="pequeno">{fase.nome.replace(/^Fase \d · /, '')}: {fase.diasComDados ? `${numero(fase.acumuladoMm)} de ${numero(fase.gatilhoMm)} mm` : 'sem dados'}</span></span> : '—'}</td>
                      <td>{a.motivoRecusa ?? ''}</td>
                    </tr>
                  )
                })}</tbody>
              </table>
            </div>
          )
        }}
      </Conteudo>
    </div>
  )
}

export function Agricultores() {
  const c = useCarteira(false)
  const [filtro, setFiltro] = useState('')
  return (
    <div className="pilha-g">
      <h1>Agricultores e fazendas</h1>
      <label className="campo"><span>Procurar</span><span className="campo-caixa"><input type="search" value={filtro} onChange={(e) => setFiltro(e.target.value)} /></span></label>
      <Conteudo pedido={c}>
        {(d) => (
          <ul className="lista-fichas">
            {d.agricultores.filter((a) => `${a.nome} ${a.nif}`.toLowerCase().includes(filtro.toLowerCase())).map((a) => {
              const fz = d.fazendas.filter((f) => f.agricultorId === a.id)
              const ps = d.parcelas.filter((p) => fz.some((f) => f.id === p.fazendaId))
              const ap = d.apolices.filter((x) => ps.some((p) => p.id === x.parcelaId))
              return (
                <li key={a.id}>
                  <details>
                    <summary><strong>{a.nome}</strong> <span className="secundario pequeno">NIF {a.nif} · {fz.length} fazenda(s) · {ap.length} apólice(s)</span></summary>
                    <div className="pilha ficha">
                      <p className="pequeno">{a.email}{a.telefone ? ` · ${a.telefone}` : ''}</p>
                      {fz.map((f) => <p key={f.id}><strong>{f.nome}</strong> · {numero(f.areaHectares)} ha · {f.localizacao.municipio}, {f.localizacao.provinciaNome} · parcelas: {ps.filter((p) => p.fazendaId === f.id).map((p) => `${p.nome} (${p.culturaNome}, ${numero(p.areaHectares)} ha)`).join('; ') || 'nenhuma'}</p>)}
                      {ap.map((x) => <p key={x.id} className="linha">{x.numero} <BadgeApolice estado={x.estado} /></p>)}
                    </div>
                  </details>
                </li>
              )
            })}
          </ul>
        )}
      </Conteudo>
    </div>
  )
}

/** Barras horizontais com a lista equivalente (a tabela ao lado diz o mesmo em texto). */
export function BarrasProvincia({ linhas }: { linhas: ReturnType<typeof porProvincia> }) {
  const max = Math.max(1, ...linhas.map((l) => l.apolices))
  if (linhas.length === 0) return <p className="secundario">Sem apólices.</p>
  return (
    <ul className="barras" aria-label="Apólices por província">
      {linhas.map((l) => (
        <li key={l.provincia}>
          <span className="barra-rotulo">{l.provincia}</span>
          <span className="barra-pista" aria-hidden="true"><span className="barra-activas" style={{ width: `${(l.activas / max) * 100}%` }} /><span className="barra-outras" style={{ width: `${((l.apolices - l.activas) / max) * 100}%` }} /></span>
          <span className="barra-valor num">{l.apolices} ({l.activas} activas)</span>
        </li>
      ))}
    </ul>
  )
}

export function Provincias() {
  const c = useCarteira(false)
  return (
    <div className="pilha-g">
      <h1>Distribuição por província</h1>
      <Conteudo pedido={c}>
        {(d) => {
          const l = porProvincia(d)
          return (
            <>
              <section className="bloco"><BarrasProvincia linhas={l} /><p className="legenda pequeno"><span className="chave chave-activas" /> activas <span className="chave chave-outras" /> outras (a aguardar, encerradas, recusadas)</p></section>
              <section className="bloco">
                <table className="tabela">
                  <thead><tr><th scope="col">Província</th><th scope="col" className="num">Apólices</th><th scope="col" className="num">Activas</th><th scope="col" className="num">Recusadas</th><th scope="col" className="num">Capital em vigor</th></tr></thead>
                  <tbody>{l.map((x) => <tr key={x.provincia}><td>{x.provincia}</td><td className="num">{x.apolices}</td><td className="num">{x.activas}</td><td className="num">{x.recusadas}</td><td className="num">{aoa(x.capital, { casas: false })}</td></tr>)}</tbody>
                </table>
              </section>
            </>
          )
        }}
      </Conteudo>
    </div>
  )
}

export function Auditoria() {
  const lista = usePedido<RegistoAuditoria[]>((signal) => api.auditoria({ signal }), [])
  const [f, setF] = useState({ quem: '', accao: '' })
  if (!api.disponivel('auditoria')) return <div className="pilha-g"><h1>Auditoria</h1><NaoDisponivel funcao="O trilho de auditoria" /></div>
  return (
    <div className="pilha-g">
      <h1>Auditoria</h1>
      <div className="filtros" role="group" aria-label="Filtros">
        <label>Quem<input value={f.quem} onChange={(e) => setF({ ...f, quem: e.target.value })} /></label>
        <label>Acção ou entidade<input value={f.accao} onChange={(e) => setF({ ...f, accao: e.target.value })} /></label>
      </div>
      <Conteudo pedido={lista} vazio={(l) => (l.length === 0 ? <p className="secundario">Sem registos.</p> : null)}>
        {(l) => (
          <div className="tabela-rolar" role="region" aria-label="Registos de auditoria" tabIndex={0}>
            <table className="tabela">
              <thead><tr><th scope="col">Quando</th><th scope="col">Quem</th><th scope="col">Perfil</th><th scope="col">Acção</th><th scope="col">Entidade</th><th scope="col">Detalhe</th></tr></thead>
              <tbody>{l.filter((r) => r.quem.toLowerCase().includes(f.quem.toLowerCase()) && `${r.accao} ${r.entidade}`.toLowerCase().includes(f.accao.toLowerCase())).map((r) => <tr key={r.id}><td>{dataHora(r.quando)}</td><td>{r.quem}</td><td>{r.perfil}</td><td>{r.accao}</td><td>{r.entidade}</td><td>{r.detalhe}</td></tr>)}</tbody>
            </table>
          </div>
        )}
      </Conteudo>
    </div>
  )
}

/** Servidor actual: sem autorização separada; paga-se por apólice (POST …/indemnizacao/pagamento-simulado). */
export function IndemnizacoesServidor() {
  const c = useCarteira()
  const [ocupado, setOcupado] = useState('')
  async function pagar(apoliceId: string) {
    if (!window.confirm('Confirmar o pagamento simulado desta indemnização?')) return
    setOcupado(apoliceId)
    try { await api.pagarIndemnizacao(apoliceId); dadosMudaram(); mostrarToast({ titulo: 'Pagamento simulado enviado', tom: 'folha' }) } catch (x) { mostrarToast({ titulo: 'Não concluído', texto: x instanceof ApiErro ? x.message : 'Nada foi alterado.', tom: 'laterite' }) } finally { setOcupado('') }
  }
  return (
    <div className="pilha-g">
      <FaixaPagamentoSimulado />
      <header className="pilha"><h1>Indemnizações e pagamentos</h1><p className="secundario">O servidor ainda não tem o passo “autorizar”: aqui confirma-se o pagamento simulado por apólice. No modo contingência vê o fluxo completo calculado → autorizado → pago.</p></header>
      <Conteudo pedido={c}>
        {(d) => {
          const l = d.explicacoes.filter((e) => e.decisao.indemnizacao)
          return l.length === 0 ? <p className="secundario">Sem decisões ainda.</p> : (
            <div className="tabela-rolar" role="region" aria-label="Indemnizações" tabIndex={0}>
              <table className="tabela">
                <thead><tr><th scope="col">Apólice</th><th scope="col" className="num">Valor</th><th scope="col">Estado</th><th scope="col">Explicação</th><th scope="col">Acção</th></tr></thead>
                <tbody>{l.map((e) => { const i = e.decisao.indemnizacao!; return <tr key={i.id}><td>{e.apolice.numero}</td><td className="num">{aoa(i.valorCalculado)}</td><td><BadgeIndemnizacao estado={i.estado} /></td><td className="pequeno">{i.explicacao}</td><td>{i.estado === 'Calculada' && i.valorCalculado > 0 ? <button className="botao" disabled={ocupado === e.apolice.id} onClick={() => pagar(e.apolice.id)}>Confirmar pagamento simulado</button> : '—'}</td></tr> })}</tbody>
              </table>
            </div>
          )
        }}
      </Conteudo>
      <p><Link to="/nossa/eventos">Ver o cálculo de cada apólice</Link></p>
    </div>
  )
}
