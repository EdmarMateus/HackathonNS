/** A04 chuva, A06 propostas, A07 pagamento do prémio, A08 apólices, A09 eventos e pagamentos. */
import { useMemo, useState, type FormEvent } from 'react'
import { Link, useParams } from 'react-router'
import { agricultor } from '../../api/servicos'
import { novaChaveIdempotencia } from '../../api/idempotencia'
import { ApiErro } from '../../api/erros'
import type { ApoliceListaItemResponse, CondicoesApolice, EstadoVistoria, MetodoPagamento, PropostaListaItemResponse, PropostaResponse, TipoContaPagamento, VistoriaPropostaResponse } from '../../api/openapi-tipos'
import { usePedido } from '../../hooks/usePedido'
import { Conteudo, Vazio } from '../../componentes/Estados'
import { Icone } from '../../componentes/Icone'
import { dadosMudaram } from '../../estado/dados'
import { aoa, Cabecalho, Campos, data, dataHora, Etiqueta, estadoPagamentoTexto, ListaPaginada, mensagemDeErro, mm, numero, plural, MarcaEstacao } from '../kit'
import { avisoLegivel } from './Lavra'
import { ResponderVisita } from './Apoio'
import { DecomposicaoDoPremio, TabelaLimites } from '../../componentes/Premio'
import { IndiceCampanha } from '../../componentes/IndiceCampanha'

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
  const [dias, setDias] = useState(30)
  const escolhida = id || (aps.dados?.itens.find((a) => a.estado !== 'Arquivada') ?? aps.dados?.itens[0])?.id || ''
  const clima = usePedido(escolhida ? (s) => agricultor.clima(escolhida, dias, { signal: s }) : null, [escolhida, dias])
  return (
    <div className="pilha-g clima-pagina">
      <Conteudo pedido={aps} vazio={(p) => p.total === 0 ? <Vazio titulo="Ainda não tem apólice" accao={<Link className="botao" to="/agricultor/simular">Simular um seguro</Link>}>A chuva mostrada é a da zona da sua apólice.</Vazio> : null}>
        {(p) => p.itens.length > 1 ? <div className="clima-apolice-escolha"><Icone nome="escudo" tamanho={17} /><EscolherApolice apolices={p.itens} valor={escolhida} onMudar={setId} /></div> : null}
      </Conteudo>
      {escolhida && <Conteudo pedido={clima}>{(c) => {
        const serie = c.serie ?? []
        let acumulado = 0
        const pontos = serie.map((x) => {
          if (x.mm != null) acumulado += x.mm
          return { ...x, acumulado: x.mm == null ? null : acumulado }
        })
        const max = Math.max(1, c.limite?.valor ?? 0, ...pontos.map((x) => x.acumulado ?? 0))
        const emFalta = serie.filter((x) => x.mm == null).length
        const primeiraData = serie[0]?.data
        const ultimaData = serie[serie.length - 1]?.data
        const apolice = aps.dados?.itens.find((a) => a.id === escolhida)
        return <>
          <section className="clima-indicadores" aria-label="Resumo da chuva">
            <article className="clima-indicador"><span className="clima-indicador-icone chuva"><Icone nome="chuva" tamanho={19} /></span><div><small>Chuva acumulada</small><strong>{c.acumulado == null ? 'sem dados' : mm(c.acumulado)}</strong></div><span className={`clima-selo ${c.acumulado == null ? 'neutro' : 'azul'}`}>{c.acumulado == null ? 'Sem observações' : 'Observado'}</span></article>
            <article className="clima-indicador"><span className="clima-indicador-icone limite"><Icone nome="info" tamanho={19} /></span><div><small>Limite da apólice</small><strong>{c.limite ? mm(c.limite.valor ?? 0) : '—'}</strong></div><span className="clima-selo neutro">No período de cobertura</span></article>
            <article className="clima-indicador"><span className="clima-indicador-icone dados"><Icone nome="escudo" tamanho={19} /></span><div><small>Dias com dados</small><strong>{c.diasComDados ?? 0} / {c.diasJanela ?? 0}</strong></div><span className={`clima-selo ${emFalta ? 'neutro' : 'verde'}`}>{emFalta ? `${emFalta} em falta` : 'Actualizado'}</span></article>
          </section>
          <section className="clima-grelha">
            <article className="bloco clima-grafico-card">
              <div className="clima-card-cabecalho"><div><span className="clima-eyebrow">PRECIPITAÇÃO</span><h2>Chuva acumulada · {primeiraData ? data(primeiraData) : '—'} — {ultimaData ? data(ultimaData) : '—'}</h2></div><label className="clima-periodo"><span className="sr-only">Período do gráfico</span><select value={dias} onChange={(e) => setDias(Number(e.target.value))}><option value={7}>Últimos 7 dias</option><option value={30}>Últimos 30 dias</option><option value={90}>Últimos 90 dias</option><option value={180}>Últimos 180 dias</option><option value={366}>Últimos 366 dias</option></select></label></div>
              {serie.some((x) => x.mm != null) ? <div className="clima-grafico-area" role="img" aria-label={`Precipitação acumulada nos últimos ${serie.length} dias; limite da apólice ${c.limite ? mm(c.limite.valor ?? 0) : 'não definido'}.`}>
                <div className="clima-eixo"><strong>mm</strong><span>{numero(Math.round(max))}</span><span>{numero(Math.round(max * 2 / 3))}</span><span>{numero(Math.round(max / 3))}</span><span>0</span></div><div className="clima-trama"><i /><i /><i /><i />{c.limite && <div className="clima-linha-limite" style={{ bottom: `${Math.min(100, (c.limite.valor ?? 0) / max * 100)}%` }}><span>Limite {mm(c.limite.valor ?? 0)}</span></div>}<div className="clima-barras">{pontos.map((p, i) => <div className={`clima-barra${p.mm == null ? ' sem-valor' : ''}${i === pontos.length - 1 ? ' ultima' : ''}`} key={`${p.data}-${i}`} title={`${data(p.data)}: ${p.mm == null ? 'sem dados' : mm(p.acumulado ?? 0)}`}><i style={{ height: p.acumulado == null ? '0%' : `${Math.max(1, p.acumulado / max * 100)}%` }} /></div>)}</div></div>
                <div className="clima-eixo-datas"><span>{primeiraData ? data(primeiraData) : ''}</span><span>{ultimaData ? data(ultimaData) : ''}</span></div>
              </div> : <p className="clima-sem-dados">Ainda não há observações para este período.</p>}
              <div className="clima-legenda"><span><i /> Chuva acumulada observada</span>{c.limite && <span><i className="limite" /> Limite da apólice</span>}{emFalta > 0 && <span>{emFalta} dias sem dados</span>}</div>
            </article>
            <aside className="bloco clima-fonte-card"><span className="clima-eyebrow">FONTE E ACTUALIZAÇÃO</span><h2>O que estes dados significam</h2>
              <div className="clima-fonte-linha"><span>Fonte</span><strong>{c.fonte?.nome ?? 'Não indicada'}</strong><small>{c.fonte?.resolucao ?? 'Fonte de precipitação da apólice'}</small></div>
              {c.estacaoNome && <div className="clima-fonte-linha"><span>Estação</span><strong>{c.estacaoNome}</strong><MarcaEstacao virtual={c.estacaoVirtual} /></div>}
              <div className="clima-fonte-linha"><span>Última actualização</span><strong>{dataHora(c.ultimaActualizacao)}</strong></div>
              <div className="clima-fonte-linha"><span>Apólice</span><strong>{apolice?.referencia ?? apolice?.numero ?? '—'}</strong><small>{apolice?.parcela?.nome ?? 'Parcela segurada'}</small></div>
              {(c.aviso || emFalta > 0) && <p className="clima-aviso"><Icone nome="info" tamanho={16} /> {c.aviso ? avisoLegivel(c.aviso) : `${emFalta} ${plural(emFalta, 'dia sem observação', 'dias sem observação')} no período do gráfico.`}</p>}
            </aside>
          </section>
          <aside className="clima-nota"><span><Icone nome="info" tamanho={17} /></span><div><strong>Observado não é previsão</strong><p>Os valores representam chuva observada na zona da apólice. Dias sem dados não são contabilizados como zero e esta informação, por si só, não determina indemnizações.</p></div></aside>
        </>
      }}</Conteudo>}
    </div>
  )
}

// ---------- A06 ----------
export function Propostas() {
  return (
    <div className="pilha-g propostas-pagina">
      <ListaPaginada carregar={(p, t, s) => agricultor.propostas(p, t, { signal: s })} singular="proposta" pluralNome="propostas"
        vazio={{ titulo: 'Ainda não pediu nenhuma proposta', texto: <Link to="/agricultor/simular">Simule um seguro para pedir a primeira.</Link> }}>
        {(itens, recarregar) => <div className="propostas-lista">{itens.map((p) => <PropostaLinha key={p.id} resumo={p} id={p.id!} onMudou={recarregar} />)}</div>}
      </ListaPaginada>
    </div>
  )
}

function PropostaLinha({ id, resumo, onMudou }: { id: string; resumo: PropostaListaItemResponse; onMudou: () => void }) {
  const p = usePedido((s) => agricultor.proposta(id, { signal: s }), [id])
  const [erro, setErro] = useState('')
  const [ocupado, setOcupado] = useState(false)
  const [compreendeRisco, setCompreendeRisco] = useState(false)
  const [aceitaCondicoes, setAceitaCondicoes] = useState(false)
  async function fazer(f: () => Promise<unknown>) {
    setErro(''); setOcupado(true)
    try { await f(); p.recarregar(); onMudou(); dadosMudaram() } catch (x) { setErro(mensagemDeErro(x)) } finally { setOcupado(false) }
  }
  return (
    <Conteudo pedido={p}>{(d) => {
      const accoes = new Set((d.proximasAccoes ?? []).map((a) => a.accao))
      const podeAceitar = accoes.has('aceitar')
      const emVistoria = d.estado === 'Aceite'
      return <div className="revisao-proposta-grelha">
        <article className="bloco revisao-proposta">
          <div className="revisao-titulo"><div><span className="agricultor-mini-kicker">PROPOSTA {d.referencia ?? resumo.referencia ?? ''}</span><h2>{podeAceitar ? 'Reveja antes de aceitar' : 'A sua proposta'}</h2></div><Etiqueta estado={emVistoria ? d.vistoria?.estado ?? 'EmAnalise' : d.estado} nome={emVistoria ? d.vistoria?.estadoNome ?? 'À espera de validação' : d.estadoNome} /></div>
          <dl className="revisao-campos">
            <div><dt>Fazenda e parcela</dt><dd>{resumo.fazenda?.nome ?? '—'} · {resumo.parcela?.nome ?? '—'}</dd></div>
            <div><dt>Cultura e campanha</dt><dd>{d.cultura ?? '—'} · {d.campanha ?? '—'}</dd></div>
            <div><dt>Produto</dt><dd>{resumo.produto?.nome ?? `Produto ${d.produtoVersao ? `v${d.produtoVersao}` : ''}`}</dd></div>
            <div><dt>Capital seguro</dt><dd>{aoa(d.capital ?? resumo.capital ?? 0)}</dd></div>
            <div><dt>Prémio</dt><dd>{aoa(d.premioTotal ?? resumo.premio ?? 0)}</dd></div>
            <div><dt>Vigência</dt><dd>{resumo.vigencia?.inicio && resumo.vigencia.fim ? `${data(resumo.vigencia.inicio)} — ${data(resumo.vigencia.fim)}` : 'Não indicada na proposta'}</dd></div>
          </dl>
          <details className="revisao-condicoes"><summary><Icone nome="documento" tamanho={16} /> Condições completas</summary>
            {d.condicoesApolice && <CondicoesDigitais c={d.condicoesApolice} />}
            {d.condicoes ? <p>{d.condicoes}</p> : <p>As condições detalhadas não foram devolvidas para esta proposta.</p>}
            {(d.avisos ?? []).map((a) => <p className="secundario pequeno" key={a}>{avisoLegivel(a)}</p>)}
          </details>
          {podeAceitar && <div className="revisao-consentimentos">
            <label><input type="checkbox" checked={compreendeRisco} onChange={(e) => setCompreendeRisco(e.target.checked)} /><span>Compreendo que pode haver perda sem activação do índice.</span></label>
            <label><input type="checkbox" checked={aceitaCondicoes} onChange={(e) => setAceitaCondicoes(e.target.checked)} /><span>Li e aceito as condições desta proposta.</span></label>
          </div>}
          {d.motivoRecusa && <p className="estado estado-erro">Proposta recusada: {d.motivoRecusa}</p>}
          {d.estado === 'Aceite' && d.vistoria && <VistoriaAgricultor v={d.vistoria} onMudou={() => { p.recarregar(); onMudou() }} />}
          {erro && <p className="estado estado-erro" role="alert">{erro}</p>}
          <div className="revisao-accoes">
            {podeAceitar && <button className="botao revisao-aceitar" disabled={ocupado || !compreendeRisco || !aceitaCondicoes} onClick={() => fazer(() => agricultor.aceitarProposta(id))}>{ocupado ? 'A confirmar…' : 'Confirmar proposta'} <Icone nome="avancar" tamanho={16} /></button>}
            {accoes.has('pagamento') && podePagar(d) && <Link className="botao revisao-aceitar" to={`/agricultor/pagamento?proposta=${id}`}>Pagar o prémio <Icone nome="avancar" tamanho={16} /></Link>}
            {emVistoria && !podePagar(d) && <p className="secundario pequeno">O pagamento do prémio fica disponível depois de o inspector validar os dados na fazenda.</p>}
            {accoes.has('emitir') && <button className="botao revisao-aceitar" disabled={ocupado} onClick={() => fazer(() => agricultor.emitirProposta(id))}>Emitir a apólice <Icone nome="avancar" tamanho={16} /></button>}
            {d.apoliceId && <Link className="botao botao-sec" to={`/agricultor/apolices/${d.apoliceId}`}>Ver apólice</Link>}
          </div>
        </article>
        <aside className="bloco revisao-informacao"><span className="revisao-selo"><Icone nome="escudo" tamanho={21} /></span><h3>{podeAceitar ? 'Aceitação informada' : 'Estado da contratação'}</h3><p>{podeAceitar ? 'Ao confirmar, a NOSSA é avisada e envia um inspector à sua fazenda. O pagamento do prémio só fica disponível depois de ele validar os dados.' : d.estado === 'Aceite' && d.vistoria ? d.vistoria.estadoNome : d.estadoNome ?? 'Acompanhe aqui os próximos passos da proposta.'}</p>
          {d.expiraEm && <div className="revisao-expira"><span>Válida até</span><strong>{dataHora(d.expiraEm)}</strong></div>}
          {d.apoliceId && <Link to={`/agricultor/apolices/${d.apoliceId}`}>Consultar apólice <Icone nome="avancar" tamanho={15} /></Link>}
        </aside>
      </div>
    }}</Conteudo>
  )
}

/** Uma proposta aceite só se paga depois de o inspector validar os dados; sem essa informação do servidor, não se paga. */
const podePagar = (d: PropostaResponse) => d.estado !== 'Aceite' || d.vistoria?.estado === 'Aprovada'

const TEXTO_VISTORIA: Record<EstadoVistoria, string> = {
  PorAtribuir: 'A NOSSA foi avisada e vai enviar um inspector à sua fazenda para validar os dados.',
  PorMarcar: 'O inspector já foi escolhido e vai marcar a data da visita.',
  DataProposta: 'O inspector propôs uma data para visitar a fazenda.',
  Marcada: 'A visita está marcada. Esteja na fazenda nessa data.',
  EmCurso: 'O inspector está a validar os dados da fazenda.',
  EmAnalise: 'A visita foi feita. A NOSSA está a analisar o relatório.',
  Aprovada: 'O inspector validou os dados da fazenda. Já pode pagar o prémio.',
}

/** A06: em que ponto está a vistoria e, quando há uma data proposta, a resposta do agricultor. */
function VistoriaAgricultor({ v, onMudou }: { v: VistoriaPropostaResponse; onMudou: () => void }) {
  return <section className="pilha vistoria-agricultor" aria-label="Vistoria à fazenda">
    <div className="linha"><strong>Vistoria à fazenda</strong><Etiqueta estado={v.estado} nome={v.estadoNome} /></div>
    <p>{v.estadoVisita === 'Reagendada' ? 'Pediu outra data. O inspector vai confirmá-la.' : v.estado ? TEXTO_VISTORIA[v.estado] : ''}</p>
    {v.dataVisita && v.estado !== 'Aprovada' && v.estado !== 'EmAnalise' && <p><strong>Data da visita:</strong> {dataHora(v.dataVisita)}</p>}
    {v.podeResponder && v.missaoId && <ResponderVisita key={v.dataVisita} missaoId={v.missaoId} onFeito={onMudou} />}
  </section>
}

// ---------- A07 ----------
export function Pagamento() {
  const q = new URLSearchParams(window.location.search).get('proposta')
  const lista = usePedido((s) => agricultor.propostas(1, 100, { signal: s }), [])
  const pendentes = (lista.dados?.itens ?? []).filter((p) => (p.estado === 'Aceite' && p.estadoVistoria === 'Aprovada') || p.estado === 'PremioPendente' || p.estado === 'ProntaAEmitir')
  const [selecao, setSeleccao] = useState(q ?? '')
  const id = q ?? (selecao || pendentes[0]?.id || '')
  return (
    <div className="pilha-g pagamento-pagina">
      <Conteudo pedido={lista} vazio={() => !id ? <Vazio titulo="Nenhum prémio por pagar">Depois de o inspector validar os dados da sua fazenda, o pagamento do prémio aparece aqui.</Vazio> : null}>
        {() => <>
          {!q && pendentes.length > 1 && <label className="campo pagamento-seleccao"><span>Proposta</span><select value={id} onChange={(e) => setSeleccao(e.target.value)}>{pendentes.map((item) => <option key={item.id} value={item.id}>{item.referencia ?? 'Proposta'} · {aoa(item.premio ?? 0)}</option>)}</select></label>}
          <PagarProposta key={id} id={id} />
        </>}
      </Conteudo>
    </div>
  )
}

function PagarProposta({ id }: { id: string }) {
  const p = usePedido((s) => agricultor.pagamentoProposta(id, { signal: s }), [id])
  const proposta = usePedido((s) => agricultor.proposta(id, { signal: s }), [id])
  const [metodo, setMetodo] = useState<MetodoPagamento | ''>('')
  // Uma chave por acção de pagamento; reutilizada se o utilizador repetir depois de uma falha de rede.
  const chave = useMemo(() => novaChaveIdempotencia('premio'), [id])
  const [erro, setErro] = useState('')
  const [erroEmissao, setErroEmissao] = useState('')
  const [ocupado, setOcupado] = useState(false)
  const [copiado, setCopiado] = useState(false)
  const [apoliceEmitidaId, setApoliceEmitidaId] = useState('')
  const [dataActivacao, setDataActivacao] = useState('')
  const [pagamentoConfirmadoLocal, setPagamentoConfirmadoLocal] = useState(false)
  const apoliceId = apoliceEmitidaId || proposta.dados?.apoliceId || ''
  const apolice = usePedido(apoliceId ? (s) => agricultor.ecraApolice(apoliceId, { signal: s }) : null, [apoliceId])
  async function iniciar() {
    setErro(''); setOcupado(true)
    try { await agricultor.iniciarPagamento(id); p.recarregar() } catch (x) { setErro(mensagemDeErro(x)) } finally { setOcupado(false) }
  }
  async function emitirApolice() {
    setErroEmissao('')
    try {
      const emitida = await agricultor.emitirProposta(id)
      setApoliceEmitidaId(emitida.id ?? '')
      setDataActivacao(emitida.dataActivacao ?? '')
      proposta.recarregar()
      dadosMudaram()
    } catch (x) { setErroEmissao(mensagemDeErro(x)) }
  }
  async function tentarEmitirApolice() {
    setOcupado(true)
    try { await emitirApolice() } finally { setOcupado(false) }
  }
  async function simular(metodoSeleccionado: MetodoPagamento) {
    setErro(''); setErroEmissao(''); setOcupado(true)
    try {
      const resultado = await agricultor.simularPagamento(id, { metodo: metodoSeleccionado }, chave)
      // O POST só resolve com sucesso depois de a simulação ser aceite; reflectir já a confirmação
      // enquanto as leituras de pagamento e de proposta actualizam os dados persistidos.
      setPagamentoConfirmadoLocal(true)
      p.recarregar(); dadosMudaram()
      try {
        const propostaActualizada = await agricultor.proposta(id)
        if (propostaActualizada.apoliceId) setApoliceEmitidaId(propostaActualizada.apoliceId)
        else if (resultado.estado === 'Paga' || propostaActualizada.proximasAccoes?.some((a) => a.accao === 'emitir')) await emitirApolice()
      } catch (x) { setErroEmissao(mensagemDeErro(x)) }
    } catch (x) {
      setErro(x instanceof ApiErro && x.naoDisponivel ? 'A simulação do pagamento não está disponível neste ambiente (produção). Use a referência para pagar pelos canais da NOSSA.' : mensagemDeErro(x))
    } finally { setOcupado(false) }
  }
  async function copiarReferencia(referencia: string) {
    try { await navigator.clipboard.writeText(referencia); setCopiado(true); window.setTimeout(() => setCopiado(false), 1800) }
    catch { setErro('Não foi possível copiar a referência. Seleccione e copie o número apresentado.') }
  }
  // O botão só aparece quando a proposta já carregou e está validada, mesmo que se abra esta página por ligação directa.
  if (!proposta.dados) return <Conteudo pedido={proposta}>{() => null}</Conteudo>
  if (!podePagar(proposta.dados)) {
    const v = proposta.dados.vistoria
    return <section className="bloco"><Vazio titulo="Ainda não pode pagar o prémio" accao={<Link className="botao" to="/agricultor/propostas">Acompanhar a proposta</Link>}>{v?.estado ? TEXTO_VISTORIA[v.estado] : ''} O pagamento fica disponível depois de o inspector validar os dados na fazenda.</Vazio></section>
  }
  return (
    <Conteudo pedido={p}>{(d) => {
      const confirmado = pagamentoConfirmadoLocal || d.estado === 'Paga'
      const metodos = d.metodosDisponiveis ?? ['MulticaixaExpress', 'ReferenciaBancaria']
      const metodoActual = metodos.includes(metodo as MetodoPagamento) ? metodo as MetodoPagamento : metodos[0]
      const activacao = dataActivacao || apolice.dados?.apolice?.dataActivacao
      return <section className="pagamento-grelha">
        <article className="bloco pagamento-cartao">
          <span className="pagamento-kicker">PAGAMENTO SIMULADO</span>
          <div className="pagamento-valor"><strong>{d.valor != null ? aoa(d.valor) : '—'}</strong><span>Prémio · Proposta {d.propostaReferencia ?? '—'}</span></div>
          {d.referenciaPagamento ? <div className="pagamento-referencia"><div><span>Referência</span><strong>{d.referenciaPagamento}</strong></div><button type="button" onClick={() => copiarReferencia(d.referenciaPagamento!)}>{copiado ? 'Copiado' : 'Copiar'}</button></div> : <div className="pagamento-referencia pendente"><div><span>Referência</span><strong>Ainda não gerada</strong></div></div>}
          {confirmado && <div className="pagamento-sucesso"><span className="pagamento-sucesso-selo"><Icone nome="certo" tamanho={24} /></span><strong>Pagamento confirmado</strong><p>{apoliceId ? `A cobertura está activa${activacao ? ` desde ${data(activacao)}` : ''}.` : 'O prémio foi confirmado. A apólice está pronta para emissão.'}</p>{erroEmissao && <p className="pagamento-emissao-erro" role="alert">{erroEmissao}</p>}{apoliceId ? <Link className="botao pagamento-sucesso-link" to={`/agricultor/apolices/${apoliceId}`}>Ver apólice emitida <Icone nome="avancar" tamanho={16} /></Link> : <button className="botao pagamento-sucesso-link" disabled={ocupado} onClick={() => void tentarEmitirApolice()}>{ocupado ? 'A emitir apólice…' : 'Emitir apólice'} <Icone nome="avancar" tamanho={16} /></button>}</div>}
          {!d.pagamentoId && !confirmado && <button className="botao pagamento-principal" disabled={ocupado} onClick={iniciar}>{ocupado ? 'A gerar referência…' : 'Gerar referência de pagamento'} <Icone nome="avancar" tamanho={16} /></button>}
          {d.pagamentoId && !confirmado && <><h2 className="pagamento-titulo-metodo">Escolha o método</h2><div className="pagamento-metodos" role="radiogroup" aria-label="Método de pagamento">{metodos.map((m) => <label className={`pagamento-metodo${metodoActual === m ? ' seleccionado' : ''}`} key={m}><input type="radio" name={`metodo-${id}`} value={m} checked={metodoActual === m} onChange={() => setMetodo(m)} /><span className="pagamento-metodo-icone"><Icone nome={m === 'MulticaixaExpress' ? 'carteira' : 'edificio'} tamanho={19} /></span><strong>{METODOS[m]}</strong>{metodoActual === m && <Icone nome="certo" tamanho={18} />}</label>)}</div><button className="botao pagamento-principal" disabled={ocupado || !metodoActual} onClick={() => metodoActual && simular(metodoActual)}>{ocupado ? 'A confirmar…' : 'Confirmar pagamento simulado'} <Icone nome="avancar" tamanho={16} /></button></>}
          {erro && <p className="estado estado-erro" role="alert">{erro}</p>}
        </article>
        <aside className="bloco pagamento-seguranca"><span className="revisao-selo"><Icone nome="escudo" tamanho={21} /></span><h2>Pagamento protegido</h2><p>Este protótipo não executa operações financeiras reais.</p>
          <div className="pagamento-seguranca-linha"><Icone nome="certo" tamanho={17} /><div><strong>Valor e referência visíveis</strong><span>Confirme os dados antes de continuar.</span></div></div>
          <div className="pagamento-seguranca-linha"><Icone nome="certo" tamanho={17} /><div><strong>Sem cobranças duplicadas</strong><span>Um estado desconhecido é verificado antes de nova tentativa.</span></div></div>
        </aside>
      </section>
    }}</Conteudo>
  )
}

// ---------- A08 ----------
export function Apolices() {
  return (
    <div className="pilha-g apolices-pagina">
      <ListaPaginada carregar={(p, t, s) => agricultor.apolices(p, t, { signal: s })} singular="apólice" pluralNome="apólices"
        vazio={{ titulo: 'Ainda não tem apólices', texto: <Link to="/agricultor/simular">Simule um seguro.</Link> }}>
        {(itens) => <div className="apolices-lista">{itens.map((a) => <article className="bloco apolice-cartao" key={a.id}>
          <header className="apolice-cartao-topo"><div><span className="agricultor-mini-kicker">APÓLICE {a.referencia ?? a.numero}</span><h2>{a.produto?.nome ?? 'Seguro agrícola'}</h2><p>{a.fazenda?.nome ?? 'Fazenda'} · {a.parcela?.nome ?? 'Parcela'}{a.provincia ? ` · ${a.provincia}` : ''}</p></div><Etiqueta estado={a.estadoCobertura} nome={a.estadoCoberturaNome} /></header>
          <div className="apolice-metricas"><div><span>Capital seguro</span><strong>{aoa(a.capital ?? 0)}</strong></div><div><span>Prémio</span><strong>{aoa(a.premio ?? 0)}</strong></div><div><span>Vigência</span><strong>{a.vigencia?.inicio && a.vigencia.fim ? `${data(a.vigencia.inicio)} — ${data(a.vigencia.fim)}` : '—'}</strong></div><div><span>Cobertura</span><strong>{a.estadoCoberturaNome ?? 'Por confirmar'}</strong></div></div>
          {(a.etapas?.length ?? 0) > 0 && <ol className="apolice-etapas">{a.etapas!.map((etapa, i) => <li className={`apolice-etapa ${etapa.estado?.toLowerCase() ?? 'pendente'}`} key={etapa.codigo ?? i}><span>{etapa.estado === 'Concluida' ? <Icone nome="certo" tamanho={14} /> : i + 1}</span><strong>{etapa.nome ?? etapa.codigo}</strong><small>{etapa.em ? data(etapa.em) : etapa.estado === 'Actual' ? 'Em curso' : etapa.estado === 'Falhada' ? 'Não concluída' : etapa.estado === 'Pendente' ? 'Pendente' : ''}</small></li>)}</ol>}
          <footer className="apolice-cartao-accoes"><Link className="botao" to={`/agricultor/apolices/${a.id}`}>Ver apólice <Icone nome="avancar" tamanho={16} /></Link><Link className="botao botao-sec" to={`/agricultor/indemnizacoes?apolice=${a.id}`}>Eventos e pagamentos</Link></footer>
        </article>)}</div>}
      </ListaPaginada>
    </div>
  )
}

export function ApoliceDetalhe() {
  const { id = '' } = useParams()
  const e = usePedido((s) => agricultor.ecraApolice(id, { signal: s }), [id])
  const lista = useApolices()
  return (
    <div className="pilha-g apolice-detalhe-pagina">
      <Link to="/agricultor/apolices" className="botao-texto"><Icone nome="voltar" /> Apólices</Link>
      <Conteudo pedido={e}>{(d) => {
        const a = d.apolice
        const resumo = lista.dados?.itens?.find((x) => x.id === id)
        const pagamento = d.pagamentos?.premio
        const etapas = resumo?.etapas ?? []
        const clienteId = a?.condicoes?.cliente?.agricultorId
        return <>
        <Indice id={id} />
        {clienteId && <ContaDePagamento agricultorId={clienteId} />}
        <HistoricoDeAvisos apoliceId={id} />
        <article className="bloco apolice-detalhe-cartao">
          <header className="apolice-cartao-topo"><div><span className="agricultor-mini-kicker">APÓLICE {a?.referencia ?? a?.numero}</span><h2>{resumo?.produto?.nome ?? d.parcela?.nome ?? 'Seguro agrícola'}</h2><p>{d.fazenda?.nome ?? 'Fazenda'} · {d.parcela?.nome ?? 'Parcela'}{a?.culturaNome ? ` · ${a.culturaNome}` : ''}{d.parcela?.areaHa != null ? ` · ${numero(d.parcela.areaHa)} ha` : ''}</p></div><Etiqueta estado={resumo?.estadoCobertura ?? a?.estado} nome={resumo?.estadoCoberturaNome ?? a?.estadoNome} /></header>
          <div className="apolice-metricas"><div><span>Capital seguro</span><strong>{a?.capital != null ? aoa(a.capital) : '—'}</strong></div><div><span>Prémio</span><strong>{a?.premioTotal != null ? aoa(a.premioTotal) : '—'}</strong></div><div><span>Vigência</span><strong>{resumo?.vigencia?.inicio && resumo.vigencia.fim ? `${data(resumo.vigencia.inicio)} — ${data(resumo.vigencia.fim)}` : '—'}</strong></div><div><span>Fonte da chuva</span><strong>{a?.fonteTipo ?? 'Não indicada'}</strong></div></div>
          {etapas.length > 0 && <ol className="apolice-etapas detalhe">{etapas.map((etapa, i) => <li className={`apolice-etapa ${etapa.estado?.toLowerCase() ?? 'pendente'}`} key={etapa.codigo ?? i}><span>{etapa.estado === 'Concluida' ? <Icone nome="certo" tamanho={14} /> : i + 1}</span><strong>{etapa.nome ?? etapa.codigo}</strong><small>{etapa.em ? data(etapa.em) : etapa.estado === 'Actual' ? 'Em curso' : etapa.estado === 'Falhada' ? 'Não concluída' : etapa.estado === 'Pendente' ? 'Pendente' : ''}</small></li>)}</ol>}
          <div className="apolice-detalhe-info"><div><span>Pagamento do prémio</span><strong>{pagamento ? pagamento.estado === 'Confirmado' ? 'Prémio confirmado (simulado)' : pagamento.estadoNome ?? pagamento.estado : 'Sem pagamento registado'}</strong>{pagamento?.confirmadoEm && <small>{dataHora(pagamento.confirmadoEm)}</small>}</div><div><span>Período de cobertura</span><strong>{a?.condicoes ? `${data(a.condicoes.periodoInicio)} a ${data(a.condicoes.periodoFim)}` : '—'}</strong></div><div><span>Activada em</span><strong>{data(a?.dataActivacao)}</strong></div></div>
          {a?.condicoes && <CondicoesDigitais c={a.condicoes} />}
          <Endossos id={id} />
          {d.proposta?.condicoes && <details className="apolice-condicoes"><summary><Icone nome="documento" tamanho={16} /> Condições da proposta</summary><p>{d.proposta.condicoes}</p></details>}
          {d.resumoExplicacao && <p className="apolice-explicacao"><strong>{d.resumoExplicacao.titulo}</strong> {d.resumoExplicacao.mensagem}</p>}
          <Avisos lista={d.avisos ?? []} />
          <footer className="apolice-cartao-accoes"><Link className="botao botao-sec" to="/agricultor/clima">Ver a chuva</Link><Link className="botao" to={`/agricultor/indemnizacoes?apolice=${id}`}>Eventos e pagamentos <Icone nome="avancar" tamanho={16} /></Link></footer>
        </article>
        </>
      }}</Conteudo>
    </div>
  )
}

function Indice({ id }: { id: string }) {
  const i = usePedido((s) => agricultor.indice(id, { signal: s }), [id])
  return <section className="bloco"><Cabecalho kicker="CHUVA DA CAMPANHA" titulo="Como está a correr" /><Conteudo pedido={i}>{(d) => <IndiceCampanha d={d} />}</Conteudo></section>
}

function HistoricoDeAvisos({ apoliceId }: { apoliceId: string }) {
  const n = usePedido((s) => agricultor.notificacoes({ signal: s }), [])
  return <section className="bloco"><Cabecalho kicker="AVISOS" titulo="Histórico de notificações" />
    <Conteudo pedido={n} vazio={(l) => l.some((x) => x.apoliceId === apoliceId) ? null : <Vazio titulo="Ainda não há avisos sobre esta apólice" />}>
      {(l) => <ol className="historico-avisos">{l.filter((x) => x.apoliceId === apoliceId).map((x) => <li key={x.id}><small className="secundario">{dataHora(x.criadaEm)}</small><br /><strong>{x.titulo}</strong><p>{x.mensagem}</p></li>)}</ol>}
    </Conteudo>
  </section>
}

const CONTAS: [TipoContaPagamento, string, string][] = [['MulticaixaExpress', 'Multicaixa Express', '9 algarismos, por exemplo 923 000 000'], ['Iban', 'IBAN', 'AO06 e mais 21 algarismos']]

/** Conta onde o cliente recebe. Sem conta validada, a indemnização não é aprovada automaticamente (Anexo A.6). */
function ContaDePagamento({ agricultorId }: { agricultorId: string }) {
  const c = usePedido((s) => agricultor.conta(agricultorId, { signal: s }), [agricultorId])
  const [tipo, setTipo] = useState<TipoContaPagamento>('MulticaixaExpress')
  const [num, setNum] = useState('')
  const [mudar, setMudar] = useState(false)
  const [erro, setErro] = useState('')
  const [ocupado, setOcupado] = useState(false)
  async function gravar(e: FormEvent) {
    e.preventDefault(); setErro(''); setOcupado(true)
    try { await agricultor.definirConta(agricultorId, { tipo, numero: num }); setNum(''); setMudar(false); c.recarregar() } catch (x) { setErro(mensagemDeErro(x)) } finally { setOcupado(false) }
  }
  return <section className="bloco"><Cabecalho kicker="PARA RECEBER" titulo="Conta de pagamento">Se houver indemnização, é para aqui que vai. A validação é simulada nesta demonstração.</Cabecalho>
    <Conteudo pedido={c}>{(d) => d.validada && !mudar
      ? <div className="linha"><span><strong>{d.tipoNome}</strong> · {d.numero}</span><Etiqueta estado="Valida" nome="Validada" /><button className="botao-texto" onClick={() => setMudar(true)}>Mudar a conta</button></div>
      : <form className="linha" onSubmit={gravar}>
        <label className="campo"><span>Tipo</span><select value={tipo} onChange={(e) => setTipo(e.target.value as TipoContaPagamento)}>{CONTAS.map(([k, nome]) => <option key={k} value={k}>{nome}</option>)}</select></label>
        <label className="campo"><span>Número ({CONTAS.find(([k]) => k === tipo)![2]})</span><input value={num} onChange={(e) => setNum(e.target.value)} autoComplete="off" /></label>
        <button className="botao" disabled={ocupado || num.trim().length < 9}>{ocupado ? 'A validar…' : 'Validar e gravar'}</button>
        {mudar && <button type="button" className="botao-texto" onClick={() => setMudar(false)}>Cancelar</button>}
      </form>}</Conteudo>
    {erro && <p className="estado estado-erro" role="alert">{erro}</p>}
  </section>
}

/** Os avisos de parâmetro por confirmar são dezenas: resumem-se numa linha que se pode abrir. */
function Avisos({ lista }: { lista: string[] }) {
  const textos = [...new Set(lista.map(avisoLegivel))]
  const parametros = textos.filter((x) => x.includes('ainda não confirmado pela NOSSA'))
  return <>
    {textos.filter((x) => !parametros.includes(x)).map((x) => <p key={x} className="secundario pequeno">{x}</p>)}
    {parametros.length > 0 && <details className="apolice-condicoes"><summary>Valores provisórios: {parametros.length} parâmetros por confirmar pela NOSSA</summary><ul>{parametros.map((x) => <li key={x}>{x}</li>)}</ul></details>}
  </>
}

/** O que fica escrito na apólice (Anexo A.4). Não muda depois de emitida. */
function CondicoesDigitais({ c }: { c: CondicoesApolice }) {
  return <section className="pilha-g">
    <TabelaLimites limites={c.limites ?? []} normalMm={c.normalMm ?? 0} />
    {c.premio && <DecomposicaoDoPremio p={c.premio} />}
    <Campos itens={[
      ['Onde se mede a chuva', <>{c.referencia?.nome ?? '—'} {c.referencia?.tipo === 'Estacao' && <MarcaEstacao virtual={c.referencia.virtual} />}</>],
      ['Período de cobertura', `${data(c.periodoInicio)} a ${data(c.periodoFim)}`],
      ['Chuva normal', `${mm(c.normalMm ?? 0)} (${c.normalPeriodo})`],
      ['Capital', c.capitalExplicacao],
      ['Fontes', `${c.fontePrincipal}; confirmação: ${c.fonteConfirmacao}${c.fonteComparacao ? `; comparação histórica: ${c.fonteComparacao}` : ''}`],
      ['Versões', `produto v${c.versoes?.produtoVersao} · parâmetros ${c.versoes?.parametros} · dados ${c.versoes?.dados}`],
    ]} />
    <details className="apolice-condicoes"><summary><Icone nome="documento" tamanho={16} /> Se faltarem dados de chuva</summary><ul>{(c.contingencia ?? []).map((x) => <li key={x}>{x}</li>)}</ul></details>
  </section>
}

function Endossos({ id }: { id: string }) {
  const e = usePedido((s) => agricultor.endossos(id, { signal: s }), [id])
  if (!e.dados?.length) return null
  return <section><h3>Alterações à apólice (endossos)</h3><ul>{e.dados.map((x) => <li key={x.id}><strong>Endosso {x.numero}</strong> · {dataHora(x.registadoEm)} · {x.motivo} {(x.alteracoes ?? []).map((a) => `${a.campo}: ${a.antes ?? '—'} → ${a.depois}`).join('; ')}</li>)}</ul></section>
}

// ---------- A09 ----------
export function Indemnizacoes() {
  const aps = useApolices()
  const [id, setId] = useState(new URLSearchParams(window.location.search).get('apolice') ?? '')
  const escolhida = id || (aps.dados?.itens.find((a) => a.estado !== 'Arquivada') ?? aps.dados?.itens[0])?.id || ''
  const apoliceEscolhida = aps.dados?.itens?.find((a) => a.id === escolhida)
  const contextoApolice = [apoliceEscolhida?.fazenda?.nome, apoliceEscolhida?.parcela?.nome].filter(Boolean).join(' · ')
  return (
    <div className="pilha-g indemnizacoes-pagina">
      <Conteudo pedido={aps} vazio={(p) => p.total === 0 ? <Vazio titulo="Ainda não tem apólice">Os eventos de chuva e os pagamentos aparecem aqui quando tiver seguro.</Vazio> : null}>
        {(p) => p.itens.length > 1 ? <div className="indemnizacoes-seleccao"><EscolherApolice apolices={p.itens} valor={escolhida} onMudar={setId} /></div> : null}
      </Conteudo>
      {escolhida && <section className="indemnizacoes-eventos">
        <ListaPaginada key={escolhida} carregar={(pg, t, s) => agricultor.eventosApolice(escolhida, pg, t, { signal: s })} deps={[escolhida]} singular="evento" pluralNome="eventos"
          vazio={{ titulo: 'Nenhum evento nesta apólice', texto: 'Enquanto a chuva ficar dentro do limite, não há evento.' }}>
          {(itens) => <div className="indemnizacoes-lista">{itens.map((e) => {
            const pagamento = e.pagamento
            const estadoPagamento = pagamento?.estado
            const etapaActual = estadoPagamento === 'Recebida' ? 5 : estadoPagamento === 'Enviada' ? 4 : estadoPagamento === 'Reservada' ? 3 : estadoPagamento === 'AAutorizar' ? 2 : estadoPagamento === 'Rejeitada' || estadoPagamento === 'Excepcao' ? 2 : 0
            const falhou = estadoPagamento === 'Rejeitada' || estadoPagamento === 'Excepcao'
            const titulo = e.nivelNome ? `${e.nivelNome} · ${numero(e.indicePct ?? 0)}% da normal` : e.indicePct != null ? `Sem evento · ${numero(e.indicePct)}% da normal` : e.direccao?.toLowerCase() === 'acima' ? 'Excesso de precipitação' : e.direccao?.toLowerCase() === 'abaixo' ? 'Défice de precipitação' : 'Evento de precipitação'
            return <article className="indemnizacao-evento" key={e.id}>
              <header className="indemnizacao-evento-topo"><div><span className="indemnizacao-kicker">EVENTO CLIMÁTICO {e.referencia}</span><h2>{titulo}</h2><p>{contextoApolice ? `${contextoApolice} · ` : ''}Período avaliado: {data(e.janelaInicio)} — {data(e.janelaFim)}</p></div><Etiqueta estado={e.estado} nome={e.estadoNome} /></header>
              <div className="indemnizacao-conteudo">
                <section className="bloco indemnizacao-calculo"><header><h3>Cálculo transparente</h3><span className="indemnizacao-dados"><Icone nome="certo" tamanho={14} /> {e.fonte ? `Fonte: ${e.fonte}` : 'Dados da apólice'}</span></header>
                  <div className="indemnizacao-valores"><div><span>Valor observado</span><strong>{e.chuvaMm != null ? mm(e.chuvaMm) : '—'}</strong></div><Icone nome="avancar" tamanho={17} /><div><span>Limite aplicável</span><strong>{e.limiteMm != null ? `${mm(e.limiteMm)}${e.direccao ? ` · ${e.direccao}` : ''}` : '—'}</strong></div><Icone nome="avancar" tamanho={17} /><div className="calculado"><span>Valor calculado</span><strong>{e.valorCalculado != null ? aoa(e.valorCalculado, { casas: false }) : '—'}</strong></div></div>
                  {pagamento?.regraAplicada && <div className="indemnizacao-regra"><Icone nome="documento" tamanho={16} /><div><strong>Regra aplicada</strong><span>{pagamento.regraAplicada}</span></div></div>}
                  {(e.jaPago ?? 0) > 0 && <p className="secundario pequeno">Já recebeu {aoa(e.jaPago!)} nesta campanha pelo mesmo tipo de evento. Esse valor foi descontado.</p>}
                  <div className="indemnizacao-medicao">{e.fonte && <span>Fonte: {e.fonte}</span>}{e.medidoEm && <span>Medição até {data(e.medidoEm)}</span>}</div>
                </section>
                <aside className="bloco indemnizacao-estado"><span className="indemnizacao-kicker">ESTADO DO PAGAMENTO</span><h3>Indemnização</h3>{pagamento ? <><ol className="indemnizacao-etapas">{['Calculada', 'Reservada', 'Enviada', 'Recebida'].map((nome, i) => { const passo = i + 1; const concluida = (passo === 1 && !!e.estado) || (passo > 1 && passo < etapaActual) || (passo === 4 && estadoPagamento === 'Recebida'); const actual = passo === etapaActual && !falhou; const etapaFalhou = falhou && passo === 2; const dataEtapa = nome === 'Reservada' ? pagamento.criadoEm : nome === 'Enviada' ? pagamento.enviadoEm : nome === 'Recebida' ? pagamento.recebidoEm : null; return <li className={`${concluida ? 'concluida' : ''}${actual ? ' actual' : ''}${etapaFalhou ? ' falhada' : ''}`} key={nome}><span>{concluida ? <Icone nome="certo" tamanho={13} /> : passo}</span><div><strong>{nome}</strong><small>{dataEtapa ? dataHora(dataEtapa) : etapaFalhou ? estadoPagamentoTexto(estadoPagamento, pagamento.estadoNome) : actual ? estadoPagamentoTexto(estadoPagamento, pagamento.estadoNome) : 'A aguardar'}</small></div></li>})}</ol><div className="indemnizacao-referencia"><span>Referência de pagamento</span><strong>{pagamento.referencia ?? '—'}</strong></div></> : <div className="indemnizacao-sem-pagamento"><Icone nome="info" tamanho={18} /><p>Ainda não existe um pagamento associado a este evento.</p><Etiqueta estado={e.estado} nome={e.estadoNome} /></div>}</aside>
              </div>
              <aside className="indemnizacao-nota"><Icone nome="info" tamanho={17} /><div><strong>Não precisa de comunicar uma ocorrência</strong><p>O evento paramétrico é avaliado com os dados observados e as regras da sua apólice.</p></div></aside>
            </article>
          })}</div>}
        </ListaPaginada>
      </section>}
      {escolhida && <section className="bloco indemnizacoes-historico">
        <Cabecalho kicker="HISTÓRICO" titulo="Pagamentos de indemnização" />
        <ListaPaginada key={`p-${escolhida}`} carregar={(pg, t, s) => agricultor.pagamentosApolice(escolhida, pg, t, { signal: s })} deps={[escolhida]} singular="pagamento" pluralNome="pagamentos"
          vazio={{ titulo: 'Nenhum pagamento nesta apólice' }}>
          {(itens) => <div className="indemnizacoes-pagamentos">{itens.map((p) => <article className="indemnizacao-pagamento" key={p.id}><div><span>Pagamento {p.referencia}</span><strong>{p.eventoReferencia ?? 'Evento'}</strong></div><strong>{p.valor != null ? aoa(p.valor) : '—'}</strong><Etiqueta estado={p.estado} nome={estadoPagamentoTexto(p.estado, p.estadoNome)} /><small>{p.estado === 'Recebida' ? `Recebido ${dataHora(p.recebidoEm)}` : p.enviadoEm ? `Enviado ${dataHora(p.enviadoEm)}` : `Criado ${dataHora(p.criadoEm)}`}</small></article>)}</div>}
        </ListaPaginada>
      </section>}
    </div>
  )
}
