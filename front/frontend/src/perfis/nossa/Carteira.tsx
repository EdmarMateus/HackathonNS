import { Fragment, useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { api, ApiErro } from '../../api'
import type { EstadoApolice, RegistoAuditoria } from '../../api/tipos'
import { Conteudo, NaoDisponivel } from '../../componentes/Estados'
import { Icone } from '../../componentes/Icone'
import { BadgeApolice, BadgeIndemnizacao } from '../../componentes/EstadoBadge'
import { FaixaPagamentoSimulado } from '../../componentes/Global'
import { usePedido } from '../../hooks/usePedido'
import { dadosMudaram, mostrarToast } from '../../estado/dados'
import { aoa, data, dataHora, hoje, numero } from '../../dominio/formato'
import { porProvincia, type Carteira } from '../../dominio/indicadores'
import { useCarteira } from './useCarteira'
import { MapaCarteira } from './MapaCarteira'

const ESTADOS: [EstadoApolice | '', string][] = [['', 'Todos'], ['AguardaPagamento', 'A aguardar pagamento'], ['Activa', 'Activas'], ['Encerrada', 'Encerradas'], ['Recusada', 'Recusadas']]

function exportarCsv(nome: string, linhas: (string | number)[][]) {
  const conteudo = '\uFEFF' + linhas.map((linha) => linha.map((valor) => `"${String(valor).replaceAll('"', '""')}"`).join(';')).join('\r\n')
  const url = URL.createObjectURL(new Blob([conteudo], { type: 'text/csv;charset=utf-8' }))
  const a = document.createElement('a'); a.href = url; a.download = nome; a.click(); window.setTimeout(() => URL.revokeObjectURL(url), 1000)
}

function linhasCsvApolices(d?: Carteira): (string | number)[][] {
  if (!d) return []
  return d.apolices.map((a) => { const p = d.parcelas.find((x) => x.id === a.parcelaId); const f = d.fazendas.find((x) => x.id === p?.fazendaId); const ag = d.agricultores.find((x) => x.id === f?.agricultorId); return [a.numero, ag?.nome ?? '', f?.localizacao.provinciaNome ?? '', a.estadoNome, a.capital, a.premioTotal] })
}

function linhasCsvAgricultores(d?: Carteira): (string | number)[][] {
  if (!d) return []
  return d.agricultores.map((a) => { const fazendas = d.fazendas.filter((f) => f.agricultorId === a.id); const parcelas = d.parcelas.filter((p) => fazendas.some((f) => f.id === p.fazendaId)); const apolices = d.apolices.filter((x) => parcelas.some((p) => p.id === x.parcelaId)); return [a.nome, a.nif, fazendas.length, apolices.length, a.telefone ?? '', a.email] })
}

export function Apolices() {
  const [q, setQ] = useSearchParams()
  const estado = (q.get('estado') ?? '') as EstadoApolice | ''
  const [busca, setBusca] = useState('')
  const [filtrosAbertos, setFiltrosAbertos] = useState(false)
  const [novaProposta, setNovaProposta] = useState(false)
  const [parcelaNova, setParcelaNova] = useState('')
  const [sementeiraNova, setSementeiraNova] = useState(hoje())
  const [aCriar, setACriar] = useState(false)
  const [apoliceAberta, setApoliceAberta] = useState<string | null>(null)
  const c = useCarteira()
  async function criarProposta(e: React.FormEvent) {
    e.preventDefault()
    if (!parcelaNova) return
    setACriar(true)
    try { const a = await api.criarApolice({ parcelaId: parcelaNova, dataSementeira: sementeiraNova }); setNovaProposta(false); dadosMudaram(); mostrarToast({ titulo: `Proposta ${a.numero} criada`, tom: 'folha' }) }
    catch (x) { mostrarToast({ titulo: 'Proposta não criada', texto: x instanceof ApiErro ? x.message : 'Tente novamente.', tom: 'laterite' }) }
    finally { setACriar(false) }
  }
  return (
    <div className="pilha-g nossa-pagina">
      <div className="nossa-filtros nossa-filtros-operacionais"><label className="campo"><span className="sr-only">Pesquisar apólices</span><span className="campo-caixa"><Icone nome="lupa" /><input value={busca} onChange={(e) => setBusca(e.target.value)} placeholder="Pesquisar em propostas e apólices…" /></span></label><button type="button" className={`botao botao-sec${filtrosAbertos ? ' activo' : ''}`} onClick={() => setFiltrosAbertos(!filtrosAbertos)}><Icone nome="parametros" tamanho={16} /> Filtros</button><button type="button" className="botao botao-sec" onClick={() => exportarCsv('propostas-e-apolices.csv', [['Referência', 'Agricultor', 'Província', 'Estado', 'Capital', 'Prémio'], ...linhasCsvApolices(c.dados)])}><Icone nome="documento" tamanho={16} /> Exportar</button><button type="button" className="botao" disabled={!c.dados?.parcelas.length} onClick={() => { setParcelaNova(c.dados?.parcelas[0]?.id ?? ''); setNovaProposta(true) }}><Icone nome="mais" tamanho={16} /> Nova proposta</button></div>
      {filtrosAbertos && <div className="nossa-filtro-expandido"><label>Estado da proposta<select value={estado} onChange={(e) => setQ(e.target.value ? { estado: e.target.value } : {})}>{ESTADOS.map(([v, n]) => <option key={v} value={v}>{n}</option>)}</select></label><button className="botao-texto" onClick={() => { setQ({}); setBusca('') }}>Limpar filtros</button></div>}
      {novaProposta && c.dados && <dialog open className="nossa-modal"><form className="bloco pilha" onSubmit={criarProposta}><header><p className="pagina-kicker">NOVA PROPOSTA</p><h2>Registar proposta de seguro</h2></header><label>Parcela<select required value={parcelaNova} onChange={(e) => setParcelaNova(e.target.value)}>{c.dados.parcelas.map((p) => <option key={p.id} value={p.id}>{p.nome} · {p.culturaNome} · {numero(p.areaHectares)} ha</option>)}</select></label><label>Data de sementeira<input required type="date" value={sementeiraNova} onChange={(e) => setSementeiraNova(e.target.value)} /></label><p className="secundario pequeno">A nova proposta começa no estado de cotação e não activa cobertura.</p><div className="linha entre"><button type="button" className="botao botao-sec" onClick={() => setNovaProposta(false)}>Cancelar</button><button className="botao" disabled={aCriar}>{aCriar ? 'A criar…' : 'Criar proposta'}</button></div></form></dialog>}
      <Conteudo pedido={c}>
        {(d) => {
          const lista = d.apolices.filter((a) => !estado || a.estado === estado).filter((a) => { const p = d.parcelas.find((x) => x.id === a.parcelaId); const f = d.fazendas.find((x) => x.id === p?.fazendaId); const ag = d.agricultores.find((x) => x.id === f?.agricultorId); return `${a.numero} ${ag?.nome ?? ''} ${f?.localizacao.provinciaNome ?? ''}`.toLowerCase().includes(busca.toLowerCase()) })
          return lista.length === 0 ? <p className="secundario">Sem apólices neste estado.</p> : (
                    <section className="bloco nossa-tabela-bloco"><div className="nossa-tabela-cabeca"><div><p className="pagina-kicker">N03 · LISTA OPERACIONAL</p><h2>Propostas e apólices</h2></div><span className="nossa-estado-tag positivo">Dados actualizados · {lista.length} registos</span></div><div className="tabela-rolar" role="region" aria-label="Apólices (desloque para o lado)" tabIndex={0}>
              <table className="tabela">
                <caption className="sr-only">{lista.length} apólices</caption>
                <thead><tr><th scope="col">Referência</th><th scope="col">Agricultor / âmbito</th><th scope="col">Assunto</th><th scope="col">Prazo</th><th scope="col">Estado</th><th scope="col" aria-label="Acções"></th></tr></thead>
                <tbody>{lista.map((a) => {
                  const p = d.parcelas.find((x) => x.id === a.parcelaId)
                  const f = d.fazendas.find((x) => x.id === p?.fazendaId)
                  const ag = d.agricultores.find((x) => x.id === f?.agricultorId)
                  const e = d.explicacoes.find((x) => x.apolice.id === a.id)
                  const fase = e?.fases.find((x) => x.estado === 'EmObservacao') ?? e?.fases.at(-1)
                  return (
                    <Fragment key={a.id}><tr className={apoliceAberta === a.id ? 'nossa-linha-aberta' : ''}>
                      <td><strong className="nossa-referencia">{a.numero}</strong><br /><small className="secundario">{data(a.dataAdesao)}</small></td>
                      <td><strong>{ag?.nome ?? '—'}</strong><br /><small className="secundario">{f?.localizacao.provinciaNome ?? 'Sem província'}</small></td>
                      <td>{f?.nome ?? p?.nome ?? 'Parcela'}{p ? <><br /><small className="secundario">{p.culturaNome} · {numero(p.areaHectares)} ha</small></> : null}</td>
                      <td>{a.dataActivacao ? data(a.dataActivacao) : a.estado === 'AguardaPagamento' ? 'Pagamento pendente' : '—'}</td>
                      <td><BadgeApolice estado={a.estado} /></td>
                      <td><button type="button" className="nossa-acao-linha" aria-expanded={apoliceAberta === a.id} aria-label={`${apoliceAberta === a.id ? 'Fechar' : 'Ver'} ${a.numero}`} onClick={() => setApoliceAberta(apoliceAberta === a.id ? null : a.id)}><Icone nome={apoliceAberta === a.id ? 'voltar' : 'avancar'} tamanho={15} /></button></td>
                    </tr>{apoliceAberta === a.id && <tr className="nossa-linha-detalhe"><td colSpan={6}><div><span><small>Capital seguro</small><strong>{aoa(a.capital, { casas: false })}</strong></span><span><small>Prémio</small><strong>{aoa(a.premioTotal)}</strong></span><span><small>Chuva da fase actual</small><strong>{fase ? fase.diasComDados ? `${numero(fase.acumuladoMm)} / ${numero(fase.gatilhoMm)} mm` : 'Sem dados' : '—'}</strong></span><span><small>Motivo</small><strong>{a.motivoRecusa ?? 'Sem ocorrências'}</strong></span><Link to={`/nossa/indemnizacoes`}>Ver decisões e pagamentos</Link></div></td></tr>}</Fragment>
                  )
                })}</tbody>
              </table>
            </div></section>
          )
        }}
      </Conteudo>
    </div>
  )
}

export function Agricultores() {
  const c = useCarteira(false)
  const [filtro, setFiltro] = useState('')
  const [filtrosAbertos, setFiltrosAbertos] = useState(false)
  const [estadoFiltro, setEstadoFiltro] = useState('todos')
  const [novoRegisto, setNovoRegisto] = useState(false)
  const [aCriar, setACriar] = useState(false)
  const [novo, setNovo] = useState({ nome: '', nif: '', telefone: '', email: '' })
  const [agricultorAberto, setAgricultorAberto] = useState<string | null>(null)
  async function criarAgricultor(e: React.FormEvent) {
    e.preventDefault(); setACriar(true)
    try { const a = await api.criarAgricultor({ nome: novo.nome.trim(), nif: novo.nif.trim(), telefone: novo.telefone.trim() || null, email: novo.email.trim() }); setNovoRegisto(false); setNovo({ nome: '', nif: '', telefone: '', email: '' }); dadosMudaram(); mostrarToast({ titulo: `${a.nome} registado`, tom: 'folha' }) }
    catch (x) { mostrarToast({ titulo: 'Registo não criado', texto: x instanceof ApiErro ? x.message : 'Verifique os dados e tente novamente.', tom: 'laterite' }) }
    finally { setACriar(false) }
  }
  return (
    <div className="pilha-g nossa-pagina">
      <div className="nossa-filtros nossa-filtros-operacionais"><label className="campo"><span className="sr-only">Pesquisar agricultores</span><span className="campo-caixa"><Icone nome="lupa" /><input type="search" placeholder="Pesquisar em agricultores…" value={filtro} onChange={(e) => setFiltro(e.target.value)} /></span></label><button type="button" className={`botao botao-sec${filtrosAbertos ? ' activo' : ''}`} onClick={() => setFiltrosAbertos(!filtrosAbertos)}><Icone nome="parametros" tamanho={16} /> Filtros</button><button type="button" className="botao botao-sec" onClick={() => exportarCsv('agricultores.csv', [['Agricultor', 'NIF', 'Fazendas', 'Apólices', 'Telefone', 'E-mail'], ...linhasCsvAgricultores(c.dados)])}><Icone nome="documento" tamanho={16} /> Exportar</button><button type="button" className="botao" onClick={() => setNovoRegisto(true)}><Icone nome="mais" tamanho={16} /> Novo registo</button></div>
      {filtrosAbertos && <div className="nossa-filtro-expandido"><label>Estado da carteira<select value={estadoFiltro} onChange={(e) => setEstadoFiltro(e.target.value)}><option value="todos">Todos</option><option value="activo">Com apólice activa</option><option value="sem">Sem apólice activa</option></select></label><button type="button" className="botao-texto" onClick={() => { setEstadoFiltro('todos'); setFiltro('') }}>Limpar filtros</button></div>}
      {novoRegisto && <dialog open className="nossa-modal"><form className="bloco pilha" onSubmit={criarAgricultor}><header><p className="pagina-kicker">NOVO REGISTO</p><h2>Registar agricultor</h2></header><label>Nome completo<input required value={novo.nome} onChange={(e) => setNovo({ ...novo, nome: e.target.value })} /></label><label>NIF<input required value={novo.nif} onChange={(e) => setNovo({ ...novo, nif: e.target.value })} /></label><div className="nossa-modal-duas-colunas"><label>Telefone<input type="tel" value={novo.telefone} onChange={(e) => setNovo({ ...novo, telefone: e.target.value })} /></label><label>E-mail<input type="email" value={novo.email} onChange={(e) => setNovo({ ...novo, email: e.target.value })} /></label></div><div className="linha entre"><button type="button" className="botao botao-sec" onClick={() => setNovoRegisto(false)}>Cancelar</button><button className="botao" disabled={aCriar}>{aCriar ? 'A guardar…' : 'Guardar registo'}</button></div></form></dialog>}
      <Conteudo pedido={c}>
        {(d) => {
          const agricultores = d.agricultores.filter((a) => { const fazendas = d.fazendas.filter((f) => f.agricultorId === a.id); const parcelas = d.parcelas.filter((p) => fazendas.some((f) => f.id === p.fazendaId)); const activas = d.apolices.some((x) => x.estado === 'Activa' && parcelas.some((p) => p.id === x.parcelaId)); return `${a.nome} ${a.nif}`.toLowerCase().includes(filtro.toLowerCase()) && (estadoFiltro === 'todos' || (estadoFiltro === 'activo' ? activas : !activas)) })
          return <section className="bloco nossa-tabela-bloco"><div className="nossa-tabela-cabeca"><div><p className="pagina-kicker">N02 · LISTA OPERACIONAL</p><h2>Agricultores</h2></div><span className="nossa-estado-tag positivo">Dados actualizados · {agricultores.length} registos</span></div><div className="tabela-rolar"><table className="tabela"><thead><tr><th scope="col">Referência</th><th scope="col">Agricultor / contacto</th><th scope="col">Fazendas e parcelas</th><th scope="col">Apólices</th><th scope="col">Estado</th><th scope="col" aria-label="Acções"></th></tr></thead><tbody>{agricultores.map((a) => {
              const fz = d.fazendas.filter((f) => f.agricultorId === a.id)
              const ps = d.parcelas.filter((p) => fz.some((f) => f.id === p.fazendaId))
              const ap = d.apolices.filter((x) => ps.some((p) => p.id === x.parcelaId))
              return <Fragment key={a.id}><tr className={agricultorAberto === a.id ? 'nossa-linha-aberta' : ''}><td><span className="nossa-referencia">AG-{a.nif.slice(-4)}</span></td><td><strong>{a.nome.replace('[DEMO] ', '')}</strong><br /><small className="secundario">{a.telefone || a.email || `NIF ${a.nif}`}</small></td><td><strong>{fz.length}</strong><br /><small className="secundario">{ps.length} parcelas</small></td><td>{ap.length}</td><td><span className={`nossa-estado-tag ${ap.some((x) => x.estado === 'Activa') ? 'positivo' : ''}`}>{ap.some((x) => x.estado === 'Activa') ? 'Activo' : ap.length ? 'Em análise' : 'Sem apólice'}</span></td><td><button type="button" className="nossa-acao-linha" aria-expanded={agricultorAberto === a.id} aria-label={`${agricultorAberto === a.id ? 'Fechar' : 'Ver'} ${a.nome}`} onClick={() => setAgricultorAberto(agricultorAberto === a.id ? null : a.id)}><Icone nome={agricultorAberto === a.id ? 'voltar' : 'avancar'} tamanho={15} /></button></td></tr>{agricultorAberto === a.id && <tr className="nossa-linha-detalhe"><td colSpan={6}><div><span><small>NIF</small><strong>{a.nif}</strong></span><span><small>Telefone</small><strong>{a.telefone || '—'}</strong></span><span><small>E-mail</small><strong>{a.email || '—'}</strong></span><span><small>Fazendas e parcelas</small><strong>{fz.map((f) => `${f.nome} · ${ps.filter((p) => p.fazendaId === f.id).length} parcelas`).join(' | ') || 'Sem fazendas'}</strong></span><Link to={`/nossa/provincias`}>Ver distribuição territorial</Link></div></td></tr>}</Fragment>
            })}</tbody></table></div><details className="nossa-lista-detalhes"><summary>Ver fazendas e parcelas da carteira</summary><div className="nossa-detalhes-grelha">{agricultores.map((a) => { const fz = d.fazendas.filter((f) => f.agricultorId === a.id); const ps = d.parcelas.filter((p) => fz.some((f) => f.id === p.fazendaId)); return <article key={a.id}><strong>{a.nome.replace('[DEMO] ', '')}</strong><span>{a.email}{a.telefone ? ` · ${a.telefone}` : ''}</span>{fz.map((f) => <p key={f.id}><b>{f.nome}</b> · {numero(f.areaHectares)} ha · {f.localizacao.municipio}, {f.localizacao.provinciaNome}<small>{ps.filter((p) => p.fazendaId === f.id).map((p) => `${p.nome} (${p.culturaNome}, ${numero(p.areaHectares)} ha)`).join(' · ') || 'Sem parcelas'}</small></p>)}</article> })}</div></details></section>
        }}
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
    <div className="pilha-g nossa-pagina">
      <Conteudo pedido={c}>
        {(d) => {
          const l = porProvincia(d)
          const provinciaDestaque = l[0]?.provincia
          const culturas = [...d.parcelas.reduce((m, p) => m.set(p.culturaNome, (m.get(p.culturaNome) ?? 0) + 1), new Map<string, number>())].sort((a, b) => b[1] - a[1]).slice(0, 5)
          const cores = ['#168653', '#52aa77', '#92c59e', '#e1ad42', '#79aab2']
          let acumulado = 0
          const donut = culturas.map(([, n], i) => { const start = acumulado; acumulado += d.parcelas.length ? n / d.parcelas.length * 100 : 0; return `${cores[i]} ${start}% ${acumulado}%` }).join(', ')
          return (
            <>
              <div className="nossa-distribuicao-top"><section className="bloco nossa-mapa-painel"><div className="nossa-tabela-cabeca"><div><p className="pagina-kicker">CARTEIRA TERRITORIAL</p><h2>{provinciaDestaque ?? 'Angola'}</h2></div><span className="nossa-estado-tag">{d.fazendas.length} fazendas</span></div><MapaCarteira fazendas={d.fazendas} provincia={provinciaDestaque} /></section><section className="bloco nossa-culturas-painel"><p className="pagina-kicker">CONCENTRAÇÃO</p><h2>Por cultura</h2><div className="nossa-donut" style={{ background: `conic-gradient(${donut || '#dfe8e0 0 100%'})` }}><span><strong>{d.parcelas.length.toLocaleString('pt-PT')}</strong><small>parcelas</small></span></div><ul>{culturas.map(([nome, n], i) => <li key={nome}><i style={{ background: cores[i] }} />{nome}<strong>{n}</strong></li>)}</ul></section></div>
              <section className="bloco nossa-tabela-bloco"><div className="nossa-tabela-cabeca"><div><p className="pagina-kicker">LISTA OPERACIONAL</p><h2>Distribuição por província</h2></div><span className="nossa-estado-tag positivo">Dados actualizados</span></div><BarrasProvincia linhas={l} /><p className="legenda pequeno"><span className="chave chave-activas" /> activas <span className="chave chave-outras" /> outras (a aguardar, encerradas, recusadas)</p>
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
    <div className="pilha-g nossa-pagina">
      <div className="nossa-filtros auditoria-filtros" role="group" aria-label="Filtros">
        <label>Quem<input value={f.quem} onChange={(e) => setF({ ...f, quem: e.target.value })} /></label>
        <label>Acção ou entidade<input value={f.accao} onChange={(e) => setF({ ...f, accao: e.target.value })} /></label>
      </div>
      <Conteudo pedido={lista} vazio={(l) => (l.length === 0 ? <p className="secundario">Sem registos.</p> : null)}>
        {(l) => (
          <section className="bloco nossa-tabela-bloco"><div className="nossa-tabela-cabeca"><div><p className="pagina-kicker">TRILHO DE ACTIVIDADE</p><h2>Equipa e auditoria</h2></div><span className="nossa-estado-tag positivo">{l.length} registos</span></div><div className="tabela-rolar" role="region" aria-label="Registos de auditoria" tabIndex={0}>
            <table className="tabela">
              <thead><tr><th scope="col">Quando</th><th scope="col">Quem</th><th scope="col">Perfil</th><th scope="col">Acção</th><th scope="col">Entidade</th><th scope="col">Detalhe</th></tr></thead>
              <tbody>{l.filter((r) => r.quem.toLowerCase().includes(f.quem.toLowerCase()) && `${r.accao} ${r.entidade}`.toLowerCase().includes(f.accao.toLowerCase())).map((r) => <tr key={r.id}><td>{dataHora(r.quando)}</td><td>{r.quem}</td><td>{r.perfil}</td><td>{r.accao}</td><td>{r.entidade}</td><td>{r.detalhe}</td></tr>)}</tbody>
            </table>
          </div></section>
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
