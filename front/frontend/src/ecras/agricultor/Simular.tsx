/** A05 simulador do Anexo A: escolhe-se uma parcela já marcada no mapa e o sistema escolhe a referência, o período, a normal, os limites, o capital e o prémio. */
import { useState } from 'react'
import { Link } from 'react-router'
import { agricultor, catalogos } from '../../api/servicos'
import type { AlternativaPremio, CotacaoResponse, ParcelaResponse, PropostaResponse } from '../../api/openapi-tipos'
import { usePedido } from '../../hooks/usePedido'
import { ChuvaMensal } from '../../componentes/ChuvaMensal'
import { Conteudo, Vazio } from '../../componentes/Estados'
import { Icone } from '../../componentes/Icone'
import { SinalGgpn } from '../../componentes/SinalGgpn'
import { DecomposicaoDoPremio, fraseLimite, HistoricoRisco, TabelaLimites } from '../../componentes/Premio'
import { dadosMudaram } from '../../estado/dados'
import { temPoligono } from '../../dominio/geometria'
import { aoa, Cabecalho, Campos, data, dataHora, mensagemDeErro, mm, numero, MarcaEstacao } from '../kit'
import { avisoLegivel } from './Lavra'

const ETAPAS = ['Parcela', 'Simulação']
export function Simular() {
  const parcelas = usePedido((s) => agricultor.parcelas(undefined, { signal: s }), [])
  const fazendas = usePedido((s) => agricultor.fazendas({ signal: s }), [])
  const ofertas = usePedido((s) => catalogos.culturasPorProvincia({ signal: s }), [])
  const [etapa, setEtapa] = useState(1)
  const [parcela, setParcela] = useState<ParcelaResponse | null>(null)
  const [capital, setCapital] = useState('')
  const [cotacao, setCotacao] = useState<CotacaoResponse | null>(null)
  const [proposta, setProposta] = useState<PropostaResponse | null>(null)
  const [erro, setErro] = useState('')
  const [ocupado, setOcupado] = useState(false)

  function escolher(p: ParcelaResponse) {
    setParcela(p); setCotacao(null); setProposta(null); setErro(''); setCapital('')
    if (temPoligono(p.geometriaGeoJson)) void fazer(async () => { setCotacao(await agricultor.cotar({ ...corpo('Nenhuma', p), capital: null })); setEtapa(2) })
  }

  const corpo = (alternativa: AlternativaPremio, p = parcela!) => {
    const c = capital.trim() ? Number(capital.replace(/\s/g, '').replace(',', '.')) : null
    return { parcelaId: p.id!, capital: c, fonteAgua: !!p.fonteAgua && p.fonteAgua.tipo !== 'SoChuva', alternativa }
  }
  async function fazer(f: () => Promise<void>) {
    setErro(''); setOcupado(true)
    try { await f() } catch (x) { setErro(mensagemDeErro(x)) } finally { setOcupado(false) }
  }
  const cotar = (alternativa: AlternativaPremio) => fazer(async () => { setProposta(null); setCotacao(await agricultor.cotar(corpo(alternativa))) })
  const propor = () => fazer(async () => { setProposta(await agricultor.criarProposta(corpo(cotacao?.alternativa ?? 'Nenhuma'))); dadosMudaram() })

  const oferta = (p?: ParcelaResponse | null) => ofertas.dados?.find((o) => o.provincia === (p?.provincia ?? fazendas.dados?.find((f) => f.id === p?.fazendaId)?.localizacao?.provincia))
  /** Porque é que esta cultura não se segura na província da fazenda; vazio se segurar (ou se ainda não se sabe). */
  const semOferta = (p: ParcelaResponse) => {
    const o = oferta(p)
    if (!o) return ''
    return o.aviso ?? (o.culturas?.some((c) => c.codigo === p.cultura) ? '' : `${p.culturaNome ?? p.cultura} não está disponível nesta província. Culturas com seguro: ${(o.culturas ?? []).map((c) => c.nome).join(', ')}.`)
  }
  const avisoOferta = parcela ? semOferta(parcela) : ''
  return (
    <div className="pilha-g simulacao-pagina">
      <Conteudo pedido={parcelas} vazio={(l) => l.length === 0 ? <Vazio titulo="Precisa de uma parcela" accao={<Link className="botao" to="/agricultor/fazendas">Registar parcela</Link>} /> : null}>
        {(lista) => <section className="simulador">
          <nav className="simulador-etapas duas" aria-label="Etapas da simulação">{ETAPAS.map((nome, i) => <div className={`simulador-etapa${etapa === i + 1 ? ' actual' : ''}${etapa > i + 1 ? ' concluida' : ''}`} key={nome}><span>{etapa > i + 1 ? <Icone nome="certo" tamanho={13} /> : i + 1}</span><small>{nome}</small></div>)}</nav>
          <div className="simulador-corpo"><span className="simulador-passo">PASSO {etapa} DE {ETAPAS.length}</span>

            {etapa === 1 && <><h2>Escolha a parcela</h2><p className="simulador-intro">A simulação calcula-se logo, com o contorno e a área guardados na parcela.</p>
              <div className="simulador-opcoes">{lista.map((p) => {
                const activa = parcela?.id === p.id
                return <button type="button" aria-pressed={activa} disabled={ocupado} className={`simulacao-opcao${activa ? ' seleccionada' : ''}`} key={p.id} onClick={() => escolher(p)}><Icone nome="planta" tamanho={22} /><strong>{fazendas.dados?.find((f) => f.id === p.fazendaId)?.nome ?? 'Fazenda'} · {p.nome}</strong><small>{p.culturaNome ?? p.cultura} · {numero(p.areaHa ?? p.areaHectares ?? 0)} ha{temPoligono(p.geometriaGeoJson) ? p.referencia ? ` · chuva medida em ${p.referencia.nome}` : '' : ' · por marcar no mapa'}</small>{activa && <span className="simulacao-seleccionada"><Icone nome="certo" tamanho={17} /></span>}</button>
              })}</div>{parcela && !temPoligono(parcela.geometriaGeoJson) && <p className="estado estado-aviso" role="status">Marque primeiro a parcela. <Link to={`/agricultor/fazendas/parcela/${parcela.id}`}>Marcar {parcela.nome} no mapa</Link></p>}
              {avisoOferta && <p className="estado estado-aviso" role="status">{avisoOferta}</p>}</>}

            {etapa === 2 && cotacao && <Resultado c={cotacao} parcelaId={parcela!.id!} ocupado={ocupado} capital={capital} onCapital={setCapital} onCotar={cotar} />}

            {erro && <p className="estado estado-erro" role="alert">{erro}</p>}
            {proposta && <div className="simulador-proposta"><strong>Proposta criada: {proposta.referencia ?? 'com sucesso'}</strong><span>Válida até {dataHora(proposta.expiraEm)}.</span><Link to="/agricultor/propostas">Ver e aceitar proposta <Icone nome="avancar" /></Link></div>}
            <footer className="simulador-accoes">
              {etapa > 1 && <button className="botao-sec simulador-voltar" type="button" onClick={() => { setEtapa(etapa - 1); setErro('') }}><Icone nome="voltar" tamanho={16} /> Voltar</button>}
              {etapa === 1 && ocupado && <p role="status">A calcular…</p>}
              {etapa === 1 && cotacao && !ocupado && <button className="botao simulador-continuar" type="button" onClick={() => setEtapa(2)}>Ver simulação <Icone nome="avancar" tamanho={16} /></button>}
              {etapa === 2 && cotacao?.elegivel && !proposta && <button className="botao simulador-continuar" type="button" disabled={ocupado} onClick={propor}>{ocupado ? 'A criar proposta…' : 'Pedir proposta'} <Icone nome="avancar" tamanho={16} /></button>}
            </footer>
          </div>
        </section>}
      </Conteudo>
    </div>
  )
}

const ha = (v?: number | null) => `${(v ?? 0).toLocaleString('pt-PT', { maximumFractionDigits: 2 })} ha`

function Resultado({ c, parcelaId, ocupado, capital, onCapital, onCotar }: { c: CotacaoResponse; parcelaId: string; ocupado: boolean; capital: string; onCapital: (v: string) => void; onCotar: (a: AlternativaPremio) => void }) {
  const limites = c.limites ?? []
  const pendentes = (c.condicoes ?? []).filter((x) => x.cumprida === false)
  const severa = limites.find((l) => l.tipo === 'Seca' && l.grau === 3)
  return <div className="pilha-g">
    <div><h2>{c.elegivel ? 'A sua simulação' : 'Ainda não é possível segurar esta lavra'}</h2>
      {!c.elegivel && <ul className="simulador-recusa">{(c.motivosRecusa ?? []).map((m) => <li key={m}>{avisoLegivel(m)}</li>)}</ul>}</div>

    {c.premio && <div className="simulador-resumo">
      <article><span>Prémio a pagar</span><strong>{aoa(c.premio.aPagar ?? 0)}</strong></article>
      <article><span>Capital seguro</span><strong>{aoa(c.capital ?? 0)}</strong></article>
      {severa && <article className="maximo"><span>{fraseLimite(severa)}, recebe</span><strong>{aoa(severa.valorAoa ?? 0)}</strong></article>}
    </div>}

    {(c.alternativas?.length ?? 0) > 0 && <section className="alternativas" aria-label="Alternativas">
      <Cabecalho kicker="ALTERNATIVAS" titulo="Outras formas de segurar">Nas condições-padrão o prémio passa {c.premio?.taxaMaximaPct} % do capital e não se vende.</Cabecalho>
      <div className="simulador-opcoes">{c.alternativas!.map((a) => {
        const activa = c.alternativa === a.codigo
        return <button type="button" key={a.codigo} aria-pressed={activa} disabled={ocupado} className={`simulacao-opcao${activa ? ' seleccionada' : ''}`} onClick={() => onCotar(activa ? 'Nenhuma' : a.codigo!)}>
          <strong>{a.titulo}</strong><small>{a.descricao}</small><span>Prémio {aoa(a.aPagar ?? 0)} · {(a.taxaComercialPct ?? 0).toLocaleString('pt-PT', { maximumFractionDigits: 2 })} % do capital{(a.premioComercial ?? 0) < (c.premio?.premioMinimo ?? 0) && ' (aplica-se o prémio mínimo)'}{a.vendavel === false && ` · continua acima do máximo de ${c.premio?.taxaMaximaPct} %: não se vende`}</span>{a.emTroca && <small>{a.emTroca}</small>}{(a.poupancaAoa ?? 0) > 0 && <span>Paga menos {aoa(a.poupancaAoa ?? 0)}</span>}{a.sugerida && <em className="sugerido">Sugerida: é a que teria pago em mais anos, das que se podem vender</em>}{activa && <span className="simulacao-seleccionada"><Icone nome="certo" tamanho={17} /></span>}</button>
      })}</div>
    </section>}

    {(c.comoPagarMenos?.length ?? 0) > 0 && <section aria-label="Como pagar menos">
      <h3>Como pagar menos</h3>
      <ul className="agua-explicacao">{c.comoPagarMenos!.map((s) => <li key={s.titulo}><strong>{s.titulo}.</strong> {s.texto}</li>)}</ul>
    </section>}

    <ChuvaMensal parcelaId={parcelaId} cultura={c.cultura} />
    {c.risco && <HistoricoRisco r={c.risco} />}
    {limites.length > 0 && <TabelaLimites limites={limites} normalMm={c.normalMm ?? 0} />}
    {c.premio && <DecomposicaoDoPremio p={c.premio} />}

    {c.referencia && c.periodo && <section>
      <h3>Escolhido pelo sistema</h3>
      <Campos itens={[
        ['Onde se mede a chuva', <>{c.referencia.nome} {c.referencia.tipo === 'Estacao' && <MarcaEstacao virtual={c.referencia.virtual} />} <em className="sugerido">{c.referencia.sugestao}</em></>],
        ['Porquê', c.referencia.motivo],
        ['Período de cobertura', `${data(c.periodo.inicio)} a ${data(c.periodo.fim)}, igual para toda a província. ${c.periodo.nota ?? ''}`],
        ['Pode aderir até', data(c.periodo.vendaAte)],
        ['Chuva normal do período', mm(c.normalMm ?? 0)],
        ['Capital', c.capitalExplicacao],
        ['Área', `declarada ${ha(c.areaDeclaradaHa)}, medida no mapa ${c.areaMedidaHa == null ? 'sem contorno' : ha(c.areaMedidaHa)}. Conta a menor das duas.`],
        [`Aptidão do solo para ${(c.culturaNome ?? c.cultura ?? '').toLowerCase()} (GGPN)`, c.terreno?.classeSolo ? `${c.terreno.classeSolo}; ${numero(c.terreno.pctApta ?? 0)} % da parcela em solo apto` : 'Sem dados'],
        ['Vigor da vegetação (NDVI)', c.terreno?.ndvi != null ? `${c.terreno.ndvi.toLocaleString('pt-PT', { minimumFractionDigits: 2 })} (mediana de ${c.terreno.ndviAno})` : 'Sem dados nesta zona'],
        ['Confirmação', c.referencia.confirmacao],
        ['Sinal GGPN', c.sinalGgpn ? <SinalGgpn s={c.sinalGgpn} /> : 'sem dados'],
        ['Comparação histórica', c.referencia.comparacaoHistorica],
      ]} />
      <div className="linha mapa-coordenadas"><label className="campo"><span>Quer segurar menos? (até {aoa(c.capitalPadrao ?? 0, { casas: false })})</span><input inputMode="decimal" value={capital} onChange={(e) => onCapital(e.target.value)} /></label><button type="button" className="botao botao-sec" disabled={ocupado} onClick={() => onCotar(c.alternativa ?? 'Nenhuma')}>Recalcular</button></div>
      <p className="secundario pequeno">Segurar menos baixa o valor a pagar, não a taxa.</p>
    </section>}

    <details className="simulador-detalhes"><summary>Condições para emitir a apólice{pendentes.length ? ` (${pendentes.length} por cumprir)` : ''}</summary>
      <ul className="condicoes-lista">{(c.condicoes ?? []).map((x) => <li key={x.codigo} className={x.cumprida === false ? 'falha' : x.cumprida ? 'ok' : ''}><Icone nome={x.cumprida === false ? 'aviso' : x.cumprida ? 'certo' : 'info'} tamanho={16} /><span><strong>{x.descricao}</strong> {x.mensagem}</span></li>)}</ul>
    </details>
    {c.avisoRiscoBase && <p className="secundario">{c.avisoRiscoBase}</p>}
    {(c.avisos?.length ?? 0) > 0 && <p className="secundario pequeno">Valores provisórios: {c.avisos!.length} parâmetros ainda não foram confirmados pela NOSSA.</p>}
  </div>
}
