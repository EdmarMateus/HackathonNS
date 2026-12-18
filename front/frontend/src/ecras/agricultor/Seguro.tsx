/** A04 chuva, A05 simular, A06 propostas, A07 pagamento do prémio, A08 apólices, A09 eventos e pagamentos. */
import { useMemo, useState } from 'react'
import { Link, useParams } from 'react-router'
import { agricultor } from '../../api/servicos'
import { novaChaveIdempotencia } from '../../api/idempotencia'
import { ApiErro } from '../../api/erros'
import type { ApoliceListaItemResponse, CotacaoResponse, MetodoPagamento, PropostaResponse } from '../../api/openapi-tipos'
import { usePedido } from '../../hooks/usePedido'
import { Conteudo, Vazio } from '../../componentes/Estados'
import { Icone } from '../../componentes/Icone'
import { dadosMudaram } from '../../estado/dados'
import { aoa, Bloco, Cabecalho, Campos, data, dataHora, Etiqueta, estadoPagamentoTexto, FaixaSimulado, ListaPaginada, mensagemDeErro, mm, numero, percentagem, plural } from '../kit'
import { avisoLegivel } from './Lavra'

const METODOS: Record<MetodoPagamento, string> = { MulticaixaExpress: 'Multicaixa Express', ReferenciaBancaria: 'Referência bancária' }

/** Apólices do agricultor (para escolher qual mostrar no clima e nos eventos). */
function useApolices() {
  return usePedido((s) => agricultor.apolices(1, 100, { signal: s }), [])
}

function EscolherApolice({ apolices, valor, onMudar }: { apolices: ApoliceListaItemResponse[]; valor: string; onMudar: (id: string) => void }) {
  if (apolices.length <= 1) return null
  return <label className="campo"><span>Apólice</span><select value={valor} onChange={(e) => onMudar(e.target.value)}>{apolices.map((a) => <option key={a.id} value={a.id}>{a.referencia ?? a.numero} · {a.parcela?.nome}</option>)}</select></label>
}

// ---------- A04 ----------
export function Clima() {
  const aps = useApolices()
  const [id, setId] = useState('')
  const escolhida = id || aps.dados?.itens[0]?.id || ''
  const clima = usePedido(escolhida ? (s) => agricultor.clima(escolhida, 30, { signal: s }) : null, [escolhida])
  return (
    <div className="pilha-g clima-pagina">
      <header className="clima-cabecalho"><div><p className="agricultor-mini-kicker">ACOMPANHAMENTO DA LAVRA</p><h1>Clima</h1><p className="secundario">Chuva observada na zona da sua apólice.</p></div><Icone nome="chuva" tamanho={25} /></header>
      <Conteudo pedido={aps} vazio={(p) => p.total === 0 ? <Vazio titulo="Ainda não tem apólice" accao={<Link className="botao" to="/agricultor/simular">Simular um seguro</Link>}>A chuva mostrada é a da zona da sua apólice.</Vazio> : null}>
        {(p) => <div className="clima-selector"><EscolherApolice apolices={p.itens} valor={escolhida} onMudar={setId} />{p.itens.length === 1 && <p className="clima-apolice-contexto"><Icone nome="escudo" tamanho={16} /> {p.itens[0].referencia ?? p.itens[0].numero} · {p.itens[0].parcela?.nome ?? 'A sua parcela'}</p>}</div>}
      </Conteudo>
      {escolhida && <Conteudo pedido={clima}>{(c) => {
        const serie = c.serie ?? []
        const max = Math.max(1, c.limite?.valor ?? 0, ...serie.map((x) => x.mm ?? 0))
        const emFalta = serie.filter((x) => x.mm == null).length
        return <>
          <section className="clima-resumo-card"><div><span>CHUVA ACUMULADA</span><strong>{mm(c.acumulado ?? 0)}</strong><small>nos últimos {plural(c.diasJanela ?? 0, 'dia', 'dias')}</small></div><div className="clima-resumo-detalhe"><span><Icone nome="chuva" tamanho={17} /> {c.fonte ? c.fonte.nome : 'Fonte por confirmar'}</span><small>{c.fonte?.resolucao ?? 'Fonte principal da zona'}</small></div></section>
          <section className="bloco clima-grafico-card"><div className="clima-titulo-card"><div><h2>Chuva diária</h2><p className="secundario pequeno">Observações na janela da apólice</p></div><span className="clima-janela">{serie.length} dias</span></div>
            {serie.length ? <div className="clima-grafico" role="img" aria-label={`Chuva diária em ${serie.length} dias; ${emFalta} dias sem valor.`}>{serie.map((p, i) => <div className={`clima-barra-coluna${p.mm == null ? ' em-falta' : ''}`} key={`${p.data}-${i}`} title={`${data(p.data)}: ${p.mm == null ? 'sem valor' : mm(p.mm)}`}><div className="clima-barra-area">{p.mm == null ? <i /> : <i style={{ height: `${Math.max(4, p.mm / max * 100)}%` }} />}</div>{(i === 0 || i === serie.length - 1 || i % Math.max(1, Math.ceil(serie.length / 6)) === 0) && <small>{data(p.data).slice(0, 5)}</small>}</div>)}</div> : <p className="clima-sem-dados">Ainda não há observações para apresentar.</p>}
            <div className="clima-legenda"><span><i /> Observado</span><span><i className="falta" /> Em falta</span>{c.limite && <span className="clima-limite">Limite: {mm(c.limite.valor ?? 0)}</span>}</div>
          </section>
          <section className="bloco clima-dados-card"><div className="clima-titulo-card"><h2>Situação dos dados</h2><span className={`clima-estado-ponto${emFalta ? ' pendente' : ''}`} /></div>
            <div className="clima-dados-linha"><span>Dias com observações</span><strong>{c.diasComDados ?? 0} de {c.diasJanela ?? 0}</strong></div>
            <div className="clima-dados-linha"><span>Última actualização</span><strong>{dataHora(c.ultimaActualizacao)}</strong></div>
            <div className="clima-dados-linha"><span>Limite da apólice</span><strong>{c.limite ? `${mm(c.limite.valor ?? 0)} · ${c.limite.direccao === 'acima' ? 'acima' : 'abaixo'} · ${plural(c.limite.janelaDias ?? 0, 'dia', 'dias')}` : 'Não definido'}</strong></div>
            {c.aviso && <p className="clima-aviso"><Icone nome="info" tamanho={16} /> {avisoLegivel(c.aviso)}</p>}
          </section>
          <section className="clima-decisao-card"><span className="clima-decisao-icone"><Icone nome="info" tamanho={18} /></span><div><strong>Em falta não significa zero.</strong><p>Os dias sem valor válido são assinalados no gráfico. A chuva apresentada é informativa; o CHIRPS por satélite não decide indemnizações.</p><span><Icone nome="escudo" tamanho={12} /> Dados da apólice seleccionada</span></div></section>
        </>
      }}</Conteudo>}
    </div>
  )
}

// ---------- A05 ----------
export function Simular() {
  const parcelas = usePedido((s) => agricultor.parcelas(undefined, { signal: s }), [])
  const [pedido, setPedido] = useState({ parcelaId: '', dataSementeira: '', capital: '' })
  const [cotacao, setCotacao] = useState<CotacaoResponse | null>(null)
  const [proposta, setProposta] = useState<PropostaResponse | null>(null)
  const [erro, setErro] = useState('')
  const [ocupado, setOcupado] = useState(false)
  const corpo = { parcelaId: pedido.parcelaId, dataSementeira: pedido.dataSementeira, capital: pedido.capital ? Number(pedido.capital.replace(/\s/g, '').replace(',', '.')) : null }

  async function cotar() {
    setErro(''); setOcupado(true); setProposta(null)
    try { setCotacao(await agricultor.cotar(corpo)) } catch (x) { setCotacao(null); setErro(mensagemDeErro(x)) } finally { setOcupado(false) }
  }
  async function propor() {
    setErro(''); setOcupado(true)
    try { setProposta(await agricultor.criarProposta(corpo)); dadosMudaram() } catch (x) { setErro(mensagemDeErro(x)) } finally { setOcupado(false) }
  }

  return (
    <div className="pilha-g">
      <Bloco>
        <Cabecalho kicker="SIMULAÇÃO" titulo="Simular o seguro de chuva">A simulação não compromete: a proposta só é criada quando a pedir.</Cabecalho>
        <Conteudo pedido={parcelas} vazio={(l) => l.length === 0 ? <Vazio titulo="Precisa de uma parcela" accao={<Link className="botao" to="/agricultor/fazendas">Registar parcela</Link>} /> : null}>
          {(l) => <div className="pilha">
            <label className="campo"><span>Parcela</span><select value={pedido.parcelaId} onChange={(e) => setPedido({ ...pedido, parcelaId: e.target.value })}><option value="">Escolha…</option>{l.map((p) => <option key={p.id} value={p.id}>{p.nome} · {p.culturaNome ?? p.cultura} · {numero(p.areaHa ?? 0)} ha</option>)}</select></label>
            <label className="campo"><span>Data da sementeira</span><input type="date" value={pedido.dataSementeira} onChange={(e) => setPedido({ ...pedido, dataSementeira: e.target.value })} /></label>
            <label className="campo"><span>Capital a segurar (AOA, opcional)</span><input inputMode="decimal" value={pedido.capital} onChange={(e) => setPedido({ ...pedido, capital: e.target.value })} placeholder="Omissão: capital por hectare do produto" /></label>
            <button className="botao" disabled={ocupado || !pedido.parcelaId || !pedido.dataSementeira} onClick={cotar}>{ocupado ? 'A calcular…' : 'Calcular prémio'}</button>
          </div>}
        </Conteudo>
        {erro && <p className="estado estado-erro" role="alert">{erro}</p>}
      </Bloco>
      {cotacao && <CotacaoVista c={cotacao} />}
      {cotacao?.elegivel && !proposta && <button className="botao" disabled={ocupado} onClick={propor}>Pedir proposta com estes valores</button>}
      {proposta && <Bloco><Cabecalho kicker="PROPOSTA CRIADA" titulo={proposta.referencia ?? 'Proposta'}>Válida até {dataHora(proposta.expiraEm)}. Aceite as condições para seguir para o pagamento do prémio.</Cabecalho><Link className="botao" to="/agricultor/propostas">Ver e aceitar a proposta <Icone nome="avancar" /></Link></Bloco>}
    </div>
  )
}

function CotacaoVista({ c }: { c: CotacaoResponse }) {
  if (!c.elegivel) return <Bloco><Cabecalho kicker="NÃO ELEGÍVEL" titulo="Ainda não é possível segurar esta parcela" />{(c.motivosRecusa ?? []).map((m) => <p key={m}>{avisoLegivel(m)}</p>)}</Bloco>
  return (
    <Bloco>
      <Cabecalho kicker={c.produto?.nome?.toUpperCase()} titulo={`Prémio: ${aoa(c.premio?.total ?? 0)}`}>Capital segurado {aoa(c.capital ?? 0)} · área {numero(c.areaSeguradaHa ?? 0)} ha · adesão até {data(c.prazoAdesaoAte)}</Cabecalho>
      <Campos itens={[
        ['Fonte da chuva', c.fonteChuva ? `${c.fonteChuva.nome}${c.fonteChuva.precisao ? ` (${c.fonteChuva.precisao})` : ''}` : '—'],
        ['Distância à estação', c.distanciaEstacaoKm != null ? `${numero(c.distanciaEstacaoKm)} km` : '—'],
        ['Prémio puro / margem / imposto', `${aoa(c.premio?.puro ?? 0)} / ${aoa(c.premio?.margem ?? 0)} / ${aoa(c.premio?.imposto ?? 0)}`],
      ]} />
      {(c.niveisIndemnizacao?.length ?? 0) > 0 && <div className="tabela-rolar"><table className="tabela"><caption className="secundario">Quanto recebe em cada nível de falta de chuva</caption><thead><tr><th>Nível</th><th>Quando</th><th className="num">% do capital</th><th className="num">Valor</th><th className="num">Probabilidade</th></tr></thead><tbody>
        {c.niveisIndemnizacao!.map((n) => <tr key={n.nivel}><td>{n.nivel}</td><td>{n.limiar}</td><td className="num">{percentagem((n.capitalPct ?? 0) / 100)}</td><td className="num">{aoa(n.valorAoa ?? 0)}</td><td className="num">{percentagem((n.probabilidadePct ?? 0) / 100)}</td></tr>)}
      </tbody></table></div>}
      {c.avisoRiscoBase && <p className="secundario"><Icone nome="info" tamanho={15} /> {c.avisoRiscoBase}</p>}
      {(c.avisos ?? []).map((a) => <p key={a} className="secundario pequeno">{avisoLegivel(a)}</p>)}
    </Bloco>
  )
}

// ---------- A06 ----------
export function Propostas() {
  return (
    <Bloco>
      <Cabecalho kicker="SUBSCRIÇÃO" titulo="As suas propostas" />
      <ListaPaginada carregar={(p, t, s) => agricultor.propostas(p, t, { signal: s })} singular="proposta" pluralNome="propostas"
        vazio={{ titulo: 'Ainda não pediu nenhuma proposta', texto: <Link to="/agricultor/simular">Simule um seguro para pedir a primeira.</Link> }}>
        {(itens, recarregar) => <div className="pilha">{itens.map((p) => <PropostaLinha key={p.id} id={p.id!} onMudou={recarregar} />)}</div>}
      </ListaPaginada>
    </Bloco>
  )
}

function PropostaLinha({ id, onMudou }: { id: string; onMudou: () => void }) {
  const p = usePedido((s) => agricultor.proposta(id, { signal: s }), [id])
  const [erro, setErro] = useState('')
  const [ocupado, setOcupado] = useState(false)
  async function fazer(f: () => Promise<unknown>) {
    setErro(''); setOcupado(true)
    try { await f(); p.recarregar(); onMudou(); dadosMudaram() } catch (x) { setErro(mensagemDeErro(x)) } finally { setOcupado(false) }
  }
  return (
    <Conteudo pedido={p}>{(d) => {
      const accoes = new Set((d.proximasAccoes ?? []).map((a) => a.accao))
      return <article className="bloco">
        <Cabecalho kicker={d.referencia ?? undefined} titulo={`Prémio ${aoa(d.premioTotal ?? 0)}`} accoes={<Etiqueta estado={d.estado} nome={d.estadoNome} />}>Capital {aoa(d.capital ?? 0)} · campanha {d.campanha} · expira {dataHora(d.expiraEm)}</Cabecalho>
        {d.condicoes && <details><summary>Condições</summary><p className="secundario">{d.condicoes}</p></details>}
        {(d.avisos ?? []).map((a) => <p key={a} className="secundario pequeno">{avisoLegivel(a)}</p>)}
        <div className="linha">
          {accoes.has('aceitar') && <button className="botao" disabled={ocupado} onClick={() => fazer(() => agricultor.aceitarProposta(id))}>Aceitar as condições</button>}
          {accoes.has('pagamento') && <Link className="botao" to={`/agricultor/pagamento?proposta=${id}`}>Pagar o prémio</Link>}
          {accoes.has('emitir') && <button className="botao" disabled={ocupado} onClick={() => fazer(() => agricultor.emitirProposta(id))}>Emitir a apólice</button>}
          {d.apoliceId && <Link className="botao botao-sec" to={`/agricultor/apolices/${d.apoliceId}`}>Ver apólice</Link>}
        </div>
        {erro && <p className="estado estado-erro" role="alert">{erro}</p>}
      </article>
    }}</Conteudo>
  )
}

// ---------- A07 ----------
export function Pagamento() {
  const q = new URLSearchParams(window.location.search).get('proposta')
  const lista = usePedido((s) => agricultor.propostas(1, 100, { signal: s }), [])
  const pendentes = (lista.dados?.itens ?? []).filter((p) => p.estado === 'Aceite' || p.estado === 'PremioPendente' || p.estado === 'ProntaAEmitir')
  const id = q ?? pendentes[0]?.id ?? ''
  return (
    <div className="pilha-g">
      <FaixaSimulado texto="o pagamento do prémio é simulado; nenhum dinheiro real é movimentado" />
      <Conteudo pedido={lista} vazio={() => !id ? <Vazio titulo="Nenhum prémio por pagar">Quando aceitar uma proposta, o pagamento do prémio aparece aqui.</Vazio> : null}>
        {() => <PagarProposta id={id} />}
      </Conteudo>
    </div>
  )
}

function PagarProposta({ id }: { id: string }) {
  const p = usePedido((s) => agricultor.pagamentoProposta(id, { signal: s }), [id])
  const [metodo, setMetodo] = useState<MetodoPagamento>('MulticaixaExpress')
  // Uma chave por acção de pagamento; reutilizada se o utilizador repetir depois de uma falha de rede.
  const chave = useMemo(() => novaChaveIdempotencia('premio'), [])
  const [erro, setErro] = useState('')
  const [ocupado, setOcupado] = useState(false)
  async function iniciar() {
    setErro(''); setOcupado(true)
    try { await agricultor.iniciarPagamento(id); p.recarregar() } catch (x) { setErro(mensagemDeErro(x)) } finally { setOcupado(false) }
  }
  async function simular() {
    setErro(''); setOcupado(true)
    try { await agricultor.simularPagamento(id, { metodo }, chave); p.recarregar(); dadosMudaram() } catch (x) {
      setErro(x instanceof ApiErro && x.naoDisponivel ? 'A simulação do pagamento não está disponível neste ambiente (produção). Use a referência para pagar pelos canais da NOSSA.' : mensagemDeErro(x))
    } finally { setOcupado(false) }
  }
  return (
    <Conteudo pedido={p}>{(d) => {
      const confirmado = d.estado === 'Confirmado'
      return <Bloco>
        <Cabecalho kicker={d.propostaReferencia ?? 'PROPOSTA'} titulo={`Prémio a pagar: ${aoa(d.valor ?? 0)}`} accoes={<Etiqueta estado={d.estado ?? 'Pendente'} nome={confirmado ? 'Prémio confirmado (simulado)' : d.estado ?? 'Por iniciar'} />} />
        <Campos itens={[['Referência de pagamento', d.referenciaPagamento ?? 'Ainda não gerada'], ['Método', d.metodo ? METODOS[d.metodo] : '—'], ['Confirmado em', dataHora(d.pagoEm)]]} />
        {!d.pagamentoId && <button className="botao" disabled={ocupado} onClick={iniciar}>Gerar a referência de pagamento</button>}
        {d.pagamentoId && !confirmado && <div className="pilha">
          <label className="campo"><span>Método</span><select value={metodo} onChange={(e) => setMetodo(e.target.value as MetodoPagamento)}>{(d.metodosDisponiveis ?? ['MulticaixaExpress', 'ReferenciaBancaria']).map((m) => <option key={m} value={m}>{METODOS[m]}</option>)}</select></label>
          <button className="botao" disabled={ocupado} onClick={simular}>Simular o pagamento</button>
        </div>}
        {confirmado && <p><Icone nome="certo" /> Prémio confirmado (simulado). A proposta segue para emissão da apólice. <Link to="/agricultor/propostas">Ver proposta</Link></p>}
        {erro && <p className="estado estado-erro" role="alert">{erro}</p>}
      </Bloco>
    }}</Conteudo>
  )
}

// ---------- A08 ----------
export function Apolices() {
  return (
    <Bloco>
      <Cabecalho kicker="SEGURO" titulo="As suas apólices" />
      <ListaPaginada carregar={(p, t, s) => agricultor.apolices(p, t, { signal: s })} singular="apólice" pluralNome="apólices"
        vazio={{ titulo: 'Ainda não tem apólices', texto: <Link to="/agricultor/simular">Simule um seguro.</Link> }}>
        {(itens) => <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Apólice</th><th>Parcela</th><th>Produto</th><th className="num">Capital</th><th>Vigência</th><th>Cobertura</th></tr></thead><tbody>
          {itens.map((a) => <tr key={a.id}><td><Link to={`/agricultor/apolices/${a.id}`}><strong>{a.referencia ?? a.numero}</strong></Link></td><td>{a.parcela?.nome}</td><td>{a.produto?.nome}</td><td className="num">{aoa(a.capital ?? 0)}</td><td>{a.vigencia ? `${data(a.vigencia.inicio)} a ${data(a.vigencia.fim)}` : '—'}</td><td><Etiqueta estado={a.estadoCobertura} nome={a.estadoCoberturaNome} /></td></tr>)}
        </tbody></table></div>}
      </ListaPaginada>
    </Bloco>
  )
}

export function ApoliceDetalhe() {
  const { id = '' } = useParams()
  const e = usePedido((s) => agricultor.ecraApolice(id, { signal: s }), [id])
  return (
    <div className="pilha-g">
      <Link to="/agricultor/apolices" className="botao-texto"><Icone nome="voltar" /> Apólices</Link>
      <Conteudo pedido={e}>{(d) => <>
        <Bloco>
          <Cabecalho kicker={d.apolice?.referencia ?? d.apolice?.numero ?? undefined} titulo={`${d.fazenda?.nome ?? ''} · ${d.parcela?.nome ?? ''}`} accoes={<Etiqueta estado={d.apolice?.estado} nome={d.apolice?.estadoNome} />} />
          <Campos itens={[['Capital', aoa(d.apolice?.capital ?? 0)], ['Prémio', aoa(d.apolice?.premioTotal ?? 0)], ['Cultura', d.apolice?.culturaNome], ['Sementeira', data(d.apolice?.dataSementeira)], ['Activada em', data(d.apolice?.dataActivacao)],
            ['Pagamento do prémio', d.pagamentos?.premio ? (d.pagamentos.premio.estado === 'Confirmado' ? 'Prémio confirmado (simulado)' : d.pagamentos.premio.estadoNome ?? d.pagamentos.premio.estado) : 'Sem pagamento registado']]} />
          {d.resumoExplicacao && <p><strong>{d.resumoExplicacao.titulo}</strong> {d.resumoExplicacao.mensagem}</p>}
          {(d.avisos ?? []).map((a) => <p key={a} className="secundario pequeno">{avisoLegivel(a)}</p>)}
          <div className="linha"><Link className="botao botao-sec" to={`/agricultor/clima`}>Ver a chuva</Link><Link className="botao botao-sec" to={`/agricultor/indemnizacoes?apolice=${id}`}>Eventos e pagamentos</Link></div>
        </Bloco>
      </>}</Conteudo>
    </div>
  )
}

// ---------- A09 ----------
export function Indemnizacoes() {
  const aps = useApolices()
  const [id, setId] = useState(new URLSearchParams(window.location.search).get('apolice') ?? '')
  const escolhida = id || aps.dados?.itens[0]?.id || ''
  return (
    <div className="pilha-g">
      <FaixaSimulado texto="as indemnizações são pagas em simulação; só dizemos 'recebido' quando o estado o confirma" />
      <Conteudo pedido={aps} vazio={(p) => p.total === 0 ? <Vazio titulo="Ainda não tem apólice">Os eventos de chuva e os pagamentos aparecem aqui quando tiver seguro.</Vazio> : null}>
        {(p) => <EscolherApolice apolices={p.itens} valor={escolhida} onMudar={setId} />}
      </Conteudo>
      {escolhida && <Bloco>
        <Cabecalho kicker="EVENTOS" titulo="Eventos de chuva da apólice">Cada evento compara a chuva medida pela fonte principal com o limite da apólice.</Cabecalho>
        <ListaPaginada key={escolhida} carregar={(pg, t, s) => agricultor.eventosApolice(escolhida, pg, t, { signal: s })} deps={[escolhida]} singular="evento" pluralNome="eventos"
          vazio={{ titulo: 'Nenhum evento nesta apólice', texto: 'Enquanto a chuva ficar dentro do limite, não há evento.' }}>
          {(itens) => <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Evento</th><th>Janela</th><th className="num">Chuva medida</th><th className="num">Limite</th><th className="num">Valor calculado</th><th>Estado</th><th>Pagamento</th></tr></thead><tbody>
            {itens.map((e) => <tr key={e.id}><td><strong>{e.referencia}</strong></td><td>{data(e.janelaInicio)} a {data(e.janelaFim)}</td><td className="num">{mm(e.chuvaMm ?? 0)}</td><td className="num">{e.limiteMm != null ? `${mm(e.limiteMm)} (${e.direccao})` : '—'}</td><td className="num">{aoa(e.valorCalculado ?? 0)}</td><td><Etiqueta estado={e.estado} nome={e.estadoNome} /></td>
              <td>{e.pagamento ? <><strong>{e.pagamento.referencia}</strong><br /><Etiqueta estado={e.pagamento.estado} nome={estadoPagamentoTexto(e.pagamento.estado, e.pagamento.estadoNome)} /></> : 'Sem pagamento'}</td></tr>)}
          </tbody></table></div>}
        </ListaPaginada>
      </Bloco>}
      {escolhida && <Bloco>
        <Cabecalho kicker="PAGAMENTOS" titulo="Pagamentos de indemnização" />
        <ListaPaginada key={`p-${escolhida}`} carregar={(pg, t, s) => agricultor.pagamentosApolice(escolhida, pg, t, { signal: s })} deps={[escolhida]} singular="pagamento" pluralNome="pagamentos"
          vazio={{ titulo: 'Nenhum pagamento nesta apólice' }}>
          {(itens) => <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Pagamento</th><th>Evento</th><th className="num">Valor</th><th>Regra</th><th>Estado</th><th>Recebido em</th></tr></thead><tbody>
            {itens.map((p) => <tr key={p.id}><td><strong>{p.referencia}</strong></td><td>{p.eventoReferencia}</td><td className="num">{aoa(p.valor ?? 0)}</td><td>{p.regraAplicada}</td><td><Etiqueta estado={p.estado} nome={estadoPagamentoTexto(p.estado, p.estadoNome)} /></td><td>{p.estado === 'Recebida' ? dataHora(p.recebidoEm) : '—'}</td></tr>)}
          </tbody></table></div>}
        </ListaPaginada>
      </Bloco>}
    </div>
  )
}
