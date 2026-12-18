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

type QualidadeProvincia = { provincia: string; sigla: string; observados: number; esperados: number; ultimaLeitura: string | null; qualidade: number | null }

const SIGLAS_PROVINCIA: Record<string, string> = {
  Bengo: 'BGO', Benguela: 'BEN', Bie: 'BIE', Cabinda: 'CAB', Cuando: 'CUA', CuanzaNorte: 'CNO', CuanzaSul: 'CSU',
  Cubango: 'CUB', Cunene: 'CNN', Huambo: 'HUA', Huila: 'HUI', IcoloEBengo: 'IBE', Luanda: 'LUA', LundaNorte: 'LNO',
  LundaSul: 'LSU', Malanje: 'MAL', Moxico: 'MOX', MoxicoLeste: 'MLE', Namibe: 'NAM', Uige: 'UIG', Zaire: 'ZAI',
}

function diaRelativo(dia: string, deslocamento: number) {
  const dataDia = new Date(`${dia}T00:00:00Z`)
  dataDia.setUTCDate(dataDia.getUTCDate() + deslocamento)
  return dataDia.toISOString().slice(0, 10)
}

function qualidadePorProvincia(explicacoes: Explicacao[], estacoes: Estacao[], dias: number): QualidadeProvincia[] {
  const todasEstacoes = new Map<string, Estacao>()
  for (const estacao of estacoes) todasEstacoes.set(estacao.id, estacao)
  for (const e of explicacoes) if (e.estacao) todasEstacoes.set(e.estacao.id, e.estacao)

  const ultimaLeitura = explicacoes.flatMap((e) => e.fases.flatMap((f) => f.leituras.map((l) => l.data))).sort().at(-1)
  const fim = ultimaLeitura ?? new Date().toISOString().slice(0, 10)
  const inicio = diaRelativo(fim, -(dias - 1))
  const porProvincia = new Map<string, { provincia: string; esperados: Set<string>; observados: Set<string>; ultimaLeitura: string | null }>()
  for (const estacao of todasEstacoes.values()) {
    if (!porProvincia.has(estacao.provincia)) porProvincia.set(estacao.provincia, { provincia: estacao.provinciaNome, esperados: new Set(), observados: new Set(), ultimaLeitura: null })
  }

  for (const e of explicacoes) {
    if (!e.estacao) continue
    const serie = porProvincia.get(e.estacao.provincia)!
    for (const f of e.fases) {
      const inicioJanela = f.dataInicio > inicio ? f.dataInicio : inicio
      const fimJanela = f.dataFim < fim ? f.dataFim : fim
      if (inicioJanela > fimJanela) continue
      const esperadosFase = new Set<string>()
      for (let dia = inicioJanela; dia <= fimJanela; dia = diaRelativo(dia, 1)) {
        const chave = `${e.estacao.id}|${dia}`
        esperadosFase.add(chave)
        serie.esperados.add(chave)
      }
      for (const leitura of f.leituras) {
        if (leitura.data < inicioJanela || leitura.data > fimJanela) continue
        const chave = `${e.estacao.id}|${leitura.data}`
        if (esperadosFase.has(chave)) serie.observados.add(chave)
        if (!serie.ultimaLeitura || leitura.data > serie.ultimaLeitura) serie.ultimaLeitura = leitura.data
      }
    }
  }

  return [...porProvincia.entries()].map(([codigo, serie]) => ({
    provincia: serie.provincia,
    sigla: SIGLAS_PROVINCIA[codigo] ?? codigo.slice(0, 3).toUpperCase(),
    esperados: serie.esperados.size,
    observados: serie.observados.size,
    ultimaLeitura: serie.ultimaLeitura,
    qualidade: serie.esperados.size ? serie.observados.size / serie.esperados.size : null,
  })).sort((a, b) => a.provincia.localeCompare(b.provincia, 'pt-AO'))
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
    <div className="pilha-g nossa-eventos">
      <Conteudo pedido={eventos}>{(l) => {
        const recente = l[0]
        const p = recente ? lerPayload(recente) : {}
        const estacao = estacoes.dados?.find((s) => s.id === p.estacaoId)
        const alertas = l.filter((e) => e.tipo === 'AlertaSeca').length
        const leituras = l.filter((e) => e.tipo !== 'AlertaSeca').length
        const fontes = new Set(l.map((e) => e.fonte)).size
        return <>
          <section className="nossa-eventos-destaque">
            <div className="nossa-eventos-destaque-topo"><span className="nossa-eventos-sinal"><Icone nome="chuva" tamanho={19} /></span><span className="nossa-eventos-live"><i /> Actualização em tempo real</span></div>
            <div className="nossa-eventos-destaque-corpo"><div><p className="pagina-kicker">EVENTO MAIS RECENTE{recente ? ` · ${recente.fonte === 'Ggpen' ? 'GGPEN' : recente.fonte === 'Simulada' ? 'SIMULADO' : 'INAMET'}` : ''}</p><h2>{recente ? recente.tipo === 'AlertaSeca' ? 'Alerta de seca recebido' : 'Chuva diária registada' : 'À espera de eventos climáticos'}</h2><p>{estacao?.nome ?? (recente ? recente.descricao.split(':')[0] : 'As novas leituras aparecerão aqui.')}{p.data ? ` · ${data(p.data)}` : ''}</p></div><div className="nossa-eventos-valor"><strong>{p.mm != null ? mm(p.mm) : '—'}</strong><small>precipitação observada</small></div></div>
            <div className="nossa-eventos-destaque-rodape"><span><Icone nome="info" tamanho={15} /> INAMET fornece as leituras; GGPEN emite alertas.</span>{recente && <span>Recebido {dataHora(recente.recebidoEm)}</span>}</div>
          </section>
          <section className="nossa-eventos-indicadores" aria-label="Resumo dos eventos">
            <article><span className="nossa-eventos-indicador-icone verde"><Icone nome="chuva" tamanho={18} /></span><div><small>Eventos recentes</small><strong>{l.length}</strong><span>no feed carregado</span></div></article>
            <article><span className="nossa-eventos-indicador-icone azul"><Icone nome="servidor" tamanho={18} /></span><div><small>Leituras de chuva</small><strong>{leituras}</strong><span>registos recebidos</span></div></article>
            <article><span className="nossa-eventos-indicador-icone ambar"><Icone nome="aviso" tamanho={18} /></span><div><small>Alertas de seca</small><strong>{alertas}</strong><span>avisos GGPEN</span></div></article>
            <article><span className="nossa-eventos-indicador-icone neutro"><Icone nome="localizacao" tamanho={18} /></span><div><small>Fontes no feed</small><strong>{fontes}</strong><span>{estacoes.dados?.length ?? 0} estações registadas</span></div></article>
          </section>
        </>
      }}</Conteudo>
      <section className="bloco" aria-labelledby="t-feed" aria-live="polite">
        <div className="nossa-eventos-cabecalho"><div><p className="pagina-kicker">MONITORIZAÇÃO CLIMÁTICA</p><h2 id="t-feed"><span className="ao-vivo" aria-hidden="true" /> Feed de eventos</h2><p>Leituras e alertas recebidos das fontes integradas.</p></div><span className="nossa-eventos-atualizacao"><span className="ao-vivo" /> Actualiza automaticamente</span></div>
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
  const [periodo, setPeriodo] = useState(30)
  return (
    <div className="pilha-g nossa-pagina">
      <Conteudo pedido={c}>
        {(d) => {
          const q = qualidadePorEstacao(d.explicacoes)
          const serie = qualidadePorProvincia(d.explicacoes, estacoes.dados ?? [], periodo)
          const diasPossiveis = serie.reduce((s, p) => s + p.esperados, 0)
          const diasCobertos = serie.reduce((s, p) => s + p.observados, 0)
          const qualidadeMedia = diasPossiveis ? diasCobertos / diasPossiveis : null
          const suspensas = q.reduce((s, x) => s + x.janelasBloqueadas, 0)
          const fontesActivas = q.filter((x) => x.ultimaLeitura !== null).length
          const totalFontes = estacoes.dados?.length ?? 0
          const fontesSemLeitura = Math.max(0, totalFontes - fontesActivas)
          const ultimaLeitura = q.map((x) => x.ultimaLeitura).filter((x): x is string => !!x).sort().at(-1) ?? null
          const fontePrincipal = estacoes.dados?.[0]?.fonte
          const nomeFonte = fontePrincipal === 'Inamet' ? 'INAMET' : fontePrincipal === 'Ggpen' ? 'GGPEN' : fontePrincipal === 'Simulada' ? 'Simulada' : 'INAMET'
          const provinciaMaisRecente = serie.reduce<QualidadeProvincia | null>((a, b) => !b.ultimaLeitura ? a : !a || b.ultimaLeitura > (a.ultimaLeitura ?? '') ? b : a, null)
          return (
            <div className="nossa-clima">
              <section className="nossa-clima-metricas" aria-label="Indicadores de qualidade climática">
                <article>
                  <span className="nossa-clima-icone chuva"><Icone nome="chuva" tamanho={19} /></span>
                  <span className="nossa-clima-label">Fontes activas</span>
                  <strong>{estacoes.dados ? `${fontesActivas} / ${totalFontes}` : '—'}</strong>
                  <small>{fontesSemLeitura ? `${fontesSemLeitura} sem leituras associadas` : 'Todas as fontes têm leituras'}</small>
                </article>
                <article>
                  <span className="nossa-clima-icone alerta"><Icone nome={suspensas ? 'aviso' : 'certo'} tamanho={19} /></span>
                  <span className="nossa-clima-label">Dados em falta</span>
                  <strong>{suspensas} {suspensas === 1 ? 'período' : 'períodos'}</strong>
                  <small className={suspensas ? 'nossa-clima-texto-alerta' : ''}>{suspensas ? 'Requer intervenção' : 'Sem períodos bloqueados'}</small>
                </article>
                <article>
                  <span className="nossa-clima-icone qualidade"><Icone nome="certo" tamanho={19} /></span>
                  <span className="nossa-clima-label">Qualidade média</span>
                  <strong>{qualidadeMedia === null ? 'n/d' : percentagem(qualidadeMedia)}</strong>
                  <small>{diasCobertos} de {diasPossiveis} dias observados</small>
                </article>
              </section>

              <div className="nossa-clima-paineis">
                <section className="bloco nossa-clima-grafico" aria-labelledby="t-qualidade">
                  <header className="nossa-clima-cabecalho">
                    <div><p className="pagina-kicker">QUALIDADE POR PROVÍNCIA</p><h2 id="t-qualidade">Cobertura e consistência das fontes</h2></div>
                    <label className="nossa-clima-selecionar">Período<select value={periodo} onChange={(e) => setPeriodo(Number(e.target.value))}><option value={30}>Últimos 30 dias</option><option value={60}>Últimos 60 dias</option><option value={90}>Últimos 90 dias</option></select></label>
                  </header>
                  <div className="nossa-clima-plote" role="img" aria-label={`Qualidade média dos dados por província nos últimos ${periodo} dias`}>
                    <div className="nossa-clima-grelha"><i /><i /><i /></div>
                    <div className="nossa-clima-limite" style={{ top: '20%' }}><span>qualidade mínima · 80%</span></div>
                    <div className="nossa-clima-colunas">
                      {serie.map((p) => <div className="nossa-clima-coluna" key={p.sigla} title={`${p.provincia}: ${p.qualidade === null ? 'sem leituras no período' : percentagem(p.qualidade)}`}>
                        <span className={`nossa-clima-barra${p.sigla === provinciaMaisRecente?.sigla ? ' recente' : ''}`} style={{ height: `${Math.max(0, Math.min(100, (p.qualidade ?? 0) * 100))}%` }} />
                        <small>{p.sigla}</small>
                      </div>)}
                      {!serie.length && <p className="nossa-clima-sem-dados">Sem estações disponíveis.</p>}
                    </div>
                  </div>
                  <div className="nossa-clima-legenda"><span><i className="observado" />Dados observados</span><span><i className="minimo" />Qualidade mínima</span></div>
                </section>

                <aside className="bloco nossa-clima-integracoes" aria-labelledby="t-integracoes">
                  <p className="pagina-kicker">FONTE E ACTUALIZAÇÃO</p>
                  <h2 id="t-integracoes">Estado das integrações</h2>
                  <div className="nossa-clima-detalhe">
                    <span className="nossa-clima-detalhe-icone"><Icone nome="servidor" tamanho={17} /></span>
                    <div><strong>Fonte</strong><small>{nomeFonte} · {totalFontes} {totalFontes === 1 ? 'estação' : 'estações'}</small></div>
                    <span className={`nossa-clima-estado${fontesActivas ? ' disponivel' : ''}`}>{fontesActivas ? `${fontesActivas}/${totalFontes} com dados` : 'A aguardar'}</span>
                  </div>
                  <div className="nossa-clima-detalhe">
                    <span className="nossa-clima-detalhe-icone"><Icone nome="calendario" tamanho={17} /></span>
                    <div><strong>Última actualização</strong><small>{ultimaLeitura ? data(ultimaLeitura) : 'Sem leitura disponível'}</small></div>
                  </div>
                  <div className="nossa-clima-detalhe atencao">
                    <span className="nossa-clima-detalhe-icone"><Icone nome="info" tamanho={17} /></span>
                    <div><strong>Atenção</strong><small>{suspensas ? `${suspensas} ${suspensas === 1 ? 'período suspenso' : 'períodos suspensos'} por dados insuficientes.` : 'Sem períodos suspensos por falta de dados.'}</small></div>
                  </div>
                  <p className="nossa-clima-nota">O INAMET fornece as leituras de chuva. O GGPEN emite alertas e não substitui a fonte usada no cálculo.</p>
                </aside>
              </div>
            </div>
          )
        }}
      </Conteudo>
    </div>
  )
}
