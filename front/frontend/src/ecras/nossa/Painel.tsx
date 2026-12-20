/** N01 visão geral e N03 distribuição alimentados exclusivamente pela API. */
import { useState } from 'react'
import { Link } from 'react-router'
import { staff } from '../../api/servicos'
import type { DistribuicaoProvinciaResponse } from '../../api/openapi-tipos'
import { ehCulturaMvp, ehProvinciaMvp, nomeCulturaMvp } from '../../dominio/mvp'
import { usePedido } from '../../hooks/usePedido'
import { Conteudo, Vazio } from '../../componentes/Estados'
import { Icone } from '../../componentes/Icone'
import { EixoVertical, Legenda } from '../../componentes/GraficoColunas'
import { escalaDoEixo } from '../../dominio/eixo'
import { aoa, Bloco, Cabecalho, dataHora, Etiqueta, ListaPaginada, numero, percentagem, plural } from '../kit'

const variacao = (v?: number | null) => (v == null ? 'sem comparação' : `${v >= 0 ? '+' : ''}${percentagem(v / 100)} face ao mês anterior`)
const coresIndicadores = ['folha', 'terra', 'azul', 'violeta', 'ambar', 'coral']
const iconesIndicadores = ['pessoa', 'planta', 'escudo', 'carteira', 'moeda', 'aviso'] as const

export function VisaoGeral() {
  const resumo = usePedido((s) => staff.resumo({}, { signal: s }), [])
  const [meses, setMeses] = useState(6)
  const evolucao = usePedido((s) => staff.evolucao(meses, {}, { signal: s }), [meses])
  return (
    <div className="pilha-g dashboard-nossa">
      <Conteudo pedido={resumo}>{(r) => <>
        <div className="dashboard-filters" aria-label="Âmbito dos dados"><span><Icone nome="documento" /> Carteira <strong>Dados actuais</strong></span><span><Icone nome="localizacao" /> Região <strong>Todas</strong></span><span><Icone nome="planta" /> Cultura <strong>Todas</strong></span><small className="dashboard-updated">{r.geradoEm ? `Dados actualizados ${dataHora(r.geradoEm)}` : 'Resumo da carteira'}</small></div>
        <div className="dashboard-metrics">
          {[
            { nome: 'Agricultores', valor: numero(r.agricultores?.total ?? 0), nota: variacao(r.agricultores?.variacaoPct), href: '/nossa/agricultores' },
            { nome: 'Fazendas', valor: numero(r.fazendas?.total ?? 0), nota: plural(r.fazendas?.provincias ?? 0, 'província', 'províncias'), href: '/nossa/agricultores' },
            { nome: 'Apólices activas', valor: numero(r.apolicesActivas?.total ?? 0), nota: `${percentagem((r.apolicesActivas?.pctCarteira ?? 0) / 100)} da carteira`, href: '/nossa/apolices' },
            { nome: 'Prémios recebidos', valor: aoa(r.premios?.recebido ?? 0, { casas: false }), nota: `${percentagem((r.premios?.pctConfirmado ?? 0) / 100)} confirmados`, href: '/nossa/pagamentos' },
            { nome: 'Indemnizações', valor: aoa(r.indemnizacoes?.total ?? 0, { casas: false }), nota: plural(r.indemnizacoes?.pagamentos ?? 0, 'pagamento', 'pagamentos'), href: '/nossa/pagamentos' },
            { nome: 'Pedidos pendentes', valor: numero(r.pedidosPendentes?.total ?? 0), nota: plural(r.pedidosPendentes?.prioritarios ?? 0, 'prioritário', 'prioritários'), href: '/nossa/casos' },
          ].map((m, i) => <Link className="destaque" to={m.href} key={m.nome}>
            <span className="nossa-destaque-topo"><i className={`nossa-destaque-icone ${coresIndicadores[i]}`}><Icone nome={iconesIndicadores[i]} /></i><span className="destaque-nome">{m.nome}</span><Icone nome="avancar" tamanho={16} /></span>
            <strong className="destaque-valor">{m.valor}</strong><small className="nossa-destaque-nota">{m.nota}</small>
          </Link>)}
        </div>
        <div className="dashboard-panels nossa-grafico-paineis">
          <Bloco className="nossa-evolucao">
            <Cabecalho kicker="EVOLUÇÃO DA CARTEIRA" titulo="Prémios emitidos e recebidos" accoes={<label className="campo nossa-select-periodo"><span className="sr-only">Período do gráfico</span><select value={meses} onChange={(e) => setMeses(Number(e.target.value))}><option value={6}>Últimos 6 meses</option><option value={12}>Últimos 12 meses</option></select></label>} />
            <Conteudo pedido={evolucao} vazio={(e) => !e.serie?.length ? <Vazio titulo="Sem prémios no período">Ainda não há valores para representar neste intervalo.</Vazio> : null}>{(e) => <GraficoEvolucao serie={e.serie ?? []} />}</Conteudo>
          </Bloco>
          <DistribuicaoCompacta />
        </div>
        <Bloco className="nossa-tabela-bloco">
          <Cabecalho kicker="FILA PRIORITÁRIA" titulo="Requer a sua atenção" accoes={<Link to="/nossa/casos" className="botao-texto">Ver casos <Icone nome="avancar" /></Link>} />
          <ListaPaginada carregar={(p, t, s) => staff.fila(p, t, {}, { signal: s })} tamanho={5} singular="item" pluralNome="itens" vazio={{ titulo: 'Fila vazia', texto: 'Nada por tratar neste momento.' }}>
            {(itens) => <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Referência</th><th>Cliente / âmbito</th><th>Assunto</th><th>Prazo</th><th>Prioridade</th><th>Estado</th><th /></tr></thead><tbody>{itens.map((i) => <tr key={`${i.tipo}-${i.referencia}`}><td><strong>{i.referencia}</strong></td><td>{i.clienteOuAmbito}</td><td>{i.assunto}</td><td>{i.prazo ? dataHora(i.prazo) : '—'}</td><td><Etiqueta estado={i.prioridade} nome={i.prioridadeNome} /></td><td><Etiqueta estado={i.estado} /></td><td><LigacaoRecurso recurso={i.rota?.recurso} id={i.rota?.id} /></td></tr>)}</tbody></table></div>}
          </ListaPaginada>
        </Bloco>
      </>}</Conteudo>
    </div>
  )
}

function GraficoEvolucao({ serie }: { serie: { mes?: string | null; premiosEmitidos?: number; premiosRecebidos?: number }[] }) {
  const w = 720, h = 210, padX = 4, padY = 0
  const escala = escalaDoEixo(Math.max(0, ...serie.flatMap((p) => [p.premiosEmitidos ?? 0, p.premiosRecebidos ?? 0])))
  const max = escala.maximo
  const xy = (v: number, i: number) => `${padX + (serie.length < 2 ? w / 2 : i * (w - padX * 2) / (serie.length - 1))},${h - padY - (v / max) * (h - padY * 2)}`
  const line = (key: 'premiosEmitidos' | 'premiosRecebidos') => serie.map((p, i) => `${i ? 'L' : 'M'} ${xy(p[key] ?? 0, i)}`).join(' ')
  const labels = serie.map((p) => p.mes ?? '—')
  const abreviar = (v: number) => v >= 1_000_000 ? `${(v / 1_000_000).toLocaleString('pt-PT', { maximumFractionDigits: 1 })} M` : numero(v)
  return <div className="nossa-grafico-wrap">
    <div className="com-eixo"><EixoVertical unidade="Kz" marcas={escala.marcas} maximo={max} formatar={abreviar} /><svg className="nossa-grafico" viewBox={`0 0 ${w} ${h}`} role="img" aria-label={`Prémios emitidos e recebidos ao longo de ${serie.length} meses`} preserveAspectRatio="none">
      <defs><linearGradient id="premios-area" x1="0" x2="0" y1="0" y2="1"><stop offset="0%" stopColor="#218258" stopOpacity=".23" /><stop offset="100%" stopColor="#218258" stopOpacity="0" /></linearGradient></defs>
      {escala.marcas.map((m) => <line key={m} x1="0" x2={w} y1={h - m / max * h} y2={h - m / max * h} stroke="#e8eee9" strokeWidth="1" />)}
      <path d={`${line('premiosEmitidos')} L ${w - padX},${h - padY} L ${padX},${h - padY} Z`} fill="url(#premios-area)" />
      <path d={line('premiosEmitidos')} fill="none" stroke="#218258" strokeWidth="3" vectorEffect="non-scaling-stroke" />
      <path d={line('premiosRecebidos')} fill="none" stroke="#91b99f" strokeWidth="2" strokeDasharray="5 5" vectorEffect="non-scaling-stroke" />
    </svg></div>
    <div className="nossa-grafico-meses" aria-hidden="true">{labels.map((l, i) => <span key={`${l}-${i}`}>{l}</span>)}</div>
    <Legenda itens={[['linha-emitidos', `Emitidos · ${abreviar(serie.reduce((a, p) => a + (p.premiosEmitidos ?? 0), 0))} Kz`], ['linha-recebidos', `Recebidos · ${abreviar(serie.reduce((a, p) => a + (p.premiosRecebidos ?? 0), 0))} Kz`]]} />
    <details className="nossa-grafico-dados"><summary>Consultar valores por mês</summary><div className="tabela-rolar"><table className="tabela"><thead><tr><th>Mês</th><th>Emitidos (Kz)</th><th>Recebidos (Kz)</th></tr></thead><tbody>{serie.map((p, i) => <tr key={`${p.mes}-${i}`}><td>{p.mes}</td><td>{aoa(p.premiosEmitidos ?? 0, { casas: false })}</td><td>{aoa(p.premiosRecebidos ?? 0, { casas: false })}</td></tr>)}</tbody></table></div></details>
  </div>
}

/** Abre o recurso da fila no ecrã certo. */
export function LigacaoRecurso({ recurso, id }: { recurso?: string | null; id?: string | null }) {
  const destino: Record<string, string> = { casos: '/nossa/casos', pagamentos: '/nossa/pagamentos', eventos: '/nossa/eventos', propostas: '/nossa/apolices', apolices: '/nossa/apolices', missoes: '/nossa/missoes', fontes: '/nossa/clima' }
  const base = recurso ? destino[recurso] : undefined
  if (!base) return null
  return <Link className="botao-texto" to={recurso === 'casos' && id ? `${base}/${id}` : recurso === 'propostas' && id ? `${base}?proposta=${id}` : base} aria-label="Abrir item"><Icone nome="avancar" /></Link>
}

function DistribuicaoCompacta() {
  const d = usePedido((s) => staff.distribuicao({}, { signal: s }), [])
  return <Bloco className="nossa-distribuicao-resumo"><Cabecalho kicker="DISTRIBUIÇÃO" titulo="Carteira por província" accoes={<Link to="/nossa/provincias" className="botao-texto">Explorar <Icone nome="avancar" /></Link>} />
    <Conteudo pedido={d} vazio={(x) => !(x.porProvincia ?? []).some((p) => ehProvinciaMvp(p.codigo)) ? <Vazio titulo="Sem distribuição disponível" /> : null}>{(x) => {
      const top = (x.porProvincia ?? []).filter((p) => ehProvinciaMvp(p.codigo)).sort((a, b) => (b.apolicesActivas ?? 0) - (a.apolicesActivas ?? 0)).slice(0, 5)
      const max = Math.max(1, ...top.map((p) => p.apolicesActivas ?? 0))
      return <><ol className="nossa-provincia-mini">{top.map((p) => <li key={p.codigo}><div><strong>{p.nome}</strong><span>{numero(p.apolicesActivas ?? 0)} apólices</span></div><i><b style={{ width: `${(p.apolicesActivas ?? 0) / max * 100}%` }} /></i></li>)}</ol><Legenda itens={[['barra-apolices', 'Apólices activas (número)']]} /></>
    }}</Conteudo>
  </Bloco>
}

// ---------- N03 ----------
export function Distribuicao() {
  const d = usePedido((s) => staff.distribuicao({}, { signal: s }), [])
  const [ordem, setOrdem] = useState<keyof DistribuicaoProvinciaResponse>('apolicesActivas')
  return <div className="pilha-g dashboard-nossa dashboard-distribution"><Conteudo pedido={d}>{(x) => {
    const linhas = (x.porProvincia ?? []).filter((p) => ehProvinciaMvp(p.codigo)).sort((a, b) => Number(b[ordem] ?? 0) - Number(a[ordem] ?? 0))
    const culturasBrutas = (x.porCultura ?? []).filter((c) => ehCulturaMvp(c.cultura))
    const totalFazendas = culturasBrutas.reduce((a, c) => a + (c.fazendas ?? 0), 0)
    const culturas = culturasBrutas.map((c) => ({
      ...c,
      nome: nomeCulturaMvp(c.cultura, c.nome),
      pct: totalFazendas > 0 ? ((c.fazendas ?? 0) * 100) / totalFazendas : 0,
    }))
    return <>
      <div className="dashboard-filters"><span><Icone nome="localizacao" /> Províncias <strong>{linhas.length}</strong></span><span><Icone nome="planta" /> Culturas <strong>{culturas.length}</strong></span><span className="dashboard-updated">{x.geradoEm ? `Actualizado ${dataHora(x.geradoEm)}` : 'Distribuição da carteira'}</span></div>
      <div className="dashboard-panels nossa-distribuicao-top">
        <Bloco className="nossa-provincia-chart"><Cabecalho kicker="CONCENTRAÇÃO TERRITORIAL" titulo="Apólices activas por província" />
          {linhas.length === 0 ? <Vazio titulo="Sem dados territoriais" /> : <><ol className="nossa-provincia-barras">{linhas.slice(0, 8).map((p) => { const max = Math.max(1, ...linhas.map((q) => q.apolicesActivas ?? 0)); return <li key={p.codigo}><span>{p.nome}</span><i><b style={{ width: `${(p.apolicesActivas ?? 0) / max * 100}%` }} /></i><strong>{numero(p.apolicesActivas ?? 0)}</strong></li> })}</ol><Legenda itens={[['barra-apolices', 'Apólices activas (número)']]} /></>}
        </Bloco>
        <Bloco className="nossa-culturas-painel"><Cabecalho kicker="COMPOSIÇÃO" titulo="Fazendas por cultura" />
          {culturas.length === 0 ? <Vazio titulo="Sem culturas registadas" /> : <><div className="nossa-culturas-centro"><div className="nossa-donut" style={{ background: donutCulturas(culturas.map((c) => c.pct ?? 0)) }} aria-label="Distribuição percentual das fazendas por cultura"><span><strong>{numero(totalFazendas)}</strong><small>fazendas</small></span></div></div><ul className="nossa-culturas-legenda">{culturas.slice(0, 5).map((c, i) => <li key={c.cultura}><i className={`cultura-cor cultura-cor-${i % 5}`} /><span>{c.nome}</span><strong>{percentagem((c.pct ?? 0) / 100)}</strong></li>)}</ul></>}
        </Bloco>
      </div>
      <Bloco className="nossa-tabela-bloco"><Cabecalho kicker="LISTA OPERACIONAL" titulo="Distribuição" accoes={<label className="campo"><span>Ordenar por</span><select value={ordem} onChange={(e) => setOrdem(e.target.value as keyof DistribuicaoProvinciaResponse)}><option value="apolicesActivas">Apólices activas</option><option value="fazendas">Fazendas</option><option value="agricultores">Agricultores</option><option value="capitalSegurado">Capital seguro</option><option value="indemnizacoes">Indemnizações</option></select></label>} />
        <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Província</th><th className="num">Agricultores</th><th className="num">Fazendas</th><th className="num">Área</th><th className="num">Apólices activas</th><th className="num">Capital seguro</th><th className="num">Prémios</th><th className="num">Indemnizações</th><th className="num">Sinistralidade</th></tr></thead><tbody>{linhas.map((l) => <tr key={l.codigo}><td><strong>{l.nome}</strong></td><td className="num">{numero(l.agricultores ?? 0)}</td><td className="num">{numero(l.fazendas ?? 0)}</td><td className="num">{numero(l.areaHa ?? 0)} ha</td><td className="num">{numero(l.apolicesActivas ?? 0)}</td><td className="num">{aoa(l.capitalSegurado ?? 0, { casas: false })}</td><td className="num">{aoa(l.premios ?? 0, { casas: false })}</td><td className="num">{aoa(l.indemnizacoes ?? 0, { casas: false })}</td><td className="num">{l.sinistralidadePct == null ? '—' : percentagem(l.sinistralidadePct / 100)}</td></tr>)}</tbody></table></div>
      </Bloco>
      <p className="nossa-nota-permissoes"><Icone nome="escudo" /> Valores agregados da carteira disponíveis conforme o seu perfil e permissões.</p>
    </>
  }}</Conteudo></div>
}

function donutCulturas(valores: number[]) {
  const cores = ['#14583f', '#438764', '#8caf91', '#d5a448', '#91b8bf']
  let inicio = 0
  const fatias = valores.slice(0, 5).map((valor, i) => {
    const fim = Math.min(100, inicio + Math.max(0, valor))
    const fatia = `${cores[i]} ${inicio}% ${fim}%`
    inicio = fim
    return fatia
  })
  if (inicio < 100) fatias.push(`#e7eee7 ${inicio}% 100%`)
  return `conic-gradient(${fatias.join(', ')})`
}
