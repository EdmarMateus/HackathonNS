/** Peças comuns dos ecrãs do Inspector: fila local, ligação, progresso, mapa e fotografias. */
import { useEffect, useState, type ReactNode } from 'react'
import { Link } from 'react-router'
import { campo } from '../../api/servicos'
import type { MissaoResponse } from '../../api/openapi-tipos'
import { Icone } from '../../componentes/Icone'
import { podeAbrir, type Etapa } from '../../campo/etapas'
import { filaCampo, type ItemFila, type OperacaoCampo } from '../../campo/fila'
import { mosaicosEmVolta, MAPA_RUAS, MAPA_SATELITE, paraPixeis, ZOOM_MAX_RUAS, ZOOM_MAX_SATELITE } from '../../dominio/mosaicos'
import { dadosMudaram } from '../../estado/dados'
import { plural } from '../kit'

/** "continuar" abre a etapa em que a missão está. */
export const rotaMissao = (id: string, slug = 'detalhe') => `/inspector/missoes/${id}${slug === 'detalhe' ? '' : `/${slug}`}`

/** Missão aberta por último neste separador: a Sincronização volta a ela. */
const CHAVE_ULTIMA = 'cadelabs.inspector.missao'
export function ultimaMissao(): string | null {
  try { return sessionStorage.getItem(CHAVE_ULTIMA) } catch { return null }
}
export function lembrarMissao(id: string | null) {
  try { if (id) sessionStorage.setItem(CHAVE_ULTIMA, id); else sessionStorage.removeItem(CHAVE_ULTIMA) } catch { /* sem armazenamento: a Sincronização volta à lista */ }
}

export function useFila() {
  const [itens, setItens] = useState<ItemFila[]>([])
  useEffect(() => {
    let vivo = true
    const ler = () => { void filaCampo.listar().then((l) => { if (vivo) setItens(l) }) }
    ler()
    const parar = filaCampo.ouvir(ler)
    return () => { vivo = false; parar() }
  }, [])
  return itens
}

export function useOnline() {
  const [online, setOnline] = useState(() => typeof navigator === 'undefined' || navigator.onLine)
  useEffect(() => {
    const ver = () => setOnline(navigator.onLine)
    window.addEventListener('online', ver); window.addEventListener('offline', ver)
    return () => { window.removeEventListener('online', ver); window.removeEventListener('offline', ver) }
  }, [])
  return online
}

export type Resultado = { estado: 'enviada' | 'pendente' | 'rejeitada'; erro?: string }

/**
 * Guarda na fila e tenta já. Sem rede fica guardado e é reenviado com a mesma chave. Uma recusa imediata do servidor
 * sai da fila: o inspector está a ver o motivo e corrige no próprio ecrã.
 */
export async function registar(missaoId: string, op: OperacaoCampo): Promise<Resultado> {
  const item = await filaCampo.enfileirar(missaoId, op)
  // Se há envios anteriores desta missão à espera, seguem todos por ordem.
  const haAnteriores = (await filaCampo.listar()).some((i) => i.missaoId === missaoId && i.id !== item.id && i.estado !== 'rejeitada')
  if (haAnteriores) await filaCampo.reenviarPendentes()
  else await filaCampo.tentar(item)
  const fica = (await filaCampo.listar()).find((i) => i.id === item.id)
  if (!fica) { dadosMudaram(); return { estado: 'enviada' } }
  if (fica.estado !== 'rejeitada') return { estado: 'pendente' }
  await filaCampo.descartar(item.id)
  return { estado: 'rejeitada', erro: fica.erro }
}

export function Selo({ tom, children }: { tom: 'folha' | 'milho' | 'chuva' | 'laterite' | 'neutro'; children: ReactNode }) {
  return <span className={`badge badge-${tom} inspector-selo`}>{children}</span>
}

/** Quadrado com dia e mês (hora de Luanda). */
export function DiaMes({ iso, tom }: { iso?: string | null; tom: 'folha' | 'milho' }) {
  const d = iso ? new Date(iso) : null
  const f = (o: Intl.DateTimeFormatOptions) => new Intl.DateTimeFormat('pt-PT', { ...o, timeZone: 'Africa/Luanda' }).format(d!)
  return <span className={`inspector-dia inspector-dia-${tom}`}>{d ? <><strong>{f({ day: '2-digit' })}</strong><small>{f({ month: 'short' }).replace('.', '')}</small></> : <strong>—</strong>}</span>
}

/** O que conta para as etapas: tudo o que está guardado, menos o que o servidor recusou. */
export const operacoesValidas = (fila: ItemFila[], missaoId?: string) => fila.filter((i) => i.missaoId === missaoId && i.estado !== 'rejeitada')

const ZOOM = { inicial: 15, min: 6 }

/** Minimapa centrado nas coordenadas da fazenda; mostra também o ponto da chegada, quando existe. */
export function MapaMissao({ missao }: { missao: MissaoResponse }) {
  const online = useOnline()
  const [zoom, setZoom] = useState(ZOOM.inicial)
  const [satelite, setSatelite] = useState(true)
  const zoomMax = satelite ? ZOOM_MAX_SATELITE : ZOOM_MAX_RUAS
  const l = missao.parcela?.localizacao
  const fazenda = missao.parcela?.nomeFazenda ?? 'Fazenda'
  if (l?.latitude == null || l.longitude == null) return <div className="inspector-mapa inspector-mapa-vazio" role="note">
    <Icone nome="localizacao" tamanho={26} /><strong>{fazenda} não tem coordenadas registadas</strong>
    <small>{[l?.referencia, l?.comuna, l?.municipio, l?.provinciaNome].filter(Boolean).join(' · ') || 'Combine o ponto de encontro com o agricultor.'}</small>
  </div>
  const centro = { lat: l.latitude, lon: l.longitude }
  const c = missao.checkIn
  const chegada = c?.latitude != null && c.longitude != null ? paraPixeis({ lat: c.latitude, lon: c.longitude }, zoom) : null
  const meio = paraPixeis(centro, zoom)
  const a = (dx: number, dy: number) => ({ left: `calc(50% + ${dx}px)`, top: `calc(50% + ${dy}px)` })
  return <div className="inspector-mapa" role="group" aria-label={`Mapa de ${fazenda}`}>
    {mosaicosEmVolta(centro, zoom, satelite ? MAPA_SATELITE : MAPA_RUAS).map((m) => <img key={`${m.url}-${online}`} src={m.url} alt="" draggable={false} style={a(m.dx, m.dy)} onError={(e) => { e.currentTarget.hidden = true }} />)}
    {chegada && <span className="inspector-mapa-chegada" style={a(chegada.x - meio.x, chegada.y - meio.y)} title="Onde registou a chegada" />}
    <span className="inspector-mapa-pino"><Icone nome="localizacao" tamanho={18} /></span>
    <div className="inspector-mapa-botoes">
      <button type="button" onClick={() => { if (!satelite) setZoom(Math.min(zoom, ZOOM_MAX_SATELITE)); setSatelite(!satelite) }}>{satelite ? 'Ver ruas' : 'Ver satélite'}</button>
      <button type="button" aria-label="Aproximar" disabled={zoom >= zoomMax} onClick={() => setZoom(zoom + 1)}>+</button>
      <button type="button" aria-label="Afastar" disabled={zoom <= ZOOM.min} onClick={() => setZoom(zoom - 1)}>−</button>
    </div>
    <div className="inspector-mapa-rodape">
      <span><strong>{fazenda}</strong>{online ? '' : ' · sem rede, o mapa pode não aparecer'}</span>
      <a href={`https://www.openstreetmap.org/?mlat=${centro.lat}&mlon=${centro.lon}#map=15/${centro.lat}/${centro.lon}`} target="_blank" rel="noreferrer">{centro.lat.toFixed(4)}, {centro.lon.toFixed(4)} · abrir no mapa</a>
    </div>
    <small className="inspector-mapa-autoria">{satelite ? 'Imagem © Esri, Maxar, Earthstar Geographics' : '© OpenStreetMap'}</small>
  </div>
}

/** Progresso da missão: só se abre o que já foi feito e a etapa em curso. */
export function Progresso({ missaoId, etapas, actual }: { missaoId: string; etapas: Etapa[]; actual?: string }) {
  return <aside className="bloco inspector-progresso">
    <p className="inspector-kicker">Progresso da missão</p>
    <ol>{etapas.map((e, i) => {
      const aqui = e.slug === actual
      const conteudo = <><span>{e.estado === 'concluida' ? <Icone nome="certo" tamanho={22} /> : i + 1}</span><strong>{e.nome}</strong><small>{e.rotulo}</small></>
      return <li key={e.slug} className={[e.estado, aqui ? 'aqui' : ''].join(' ')}>
        {podeAbrir(e) ? <Link to={rotaMissao(missaoId, e.slug)} aria-current={aqui ? 'step' : undefined}>{conteudo}</Link>
          : <div aria-disabled="true" title="Conclua primeiro as etapas anteriores">{conteudo}</div>}
      </li>
    })}</ol>
    <p className="inspector-offline"><Icone nome="ligacao" tamanho={18} /><span><strong>Modo offline disponível</strong><small>Pode continuar esta missão sem rede enquanto a aplicação estiver aberta.</small></span></p>
  </aside>
}

/** Cabeçalho do cartão da missão, igual em todos os passos. */
export function CabecaMissao({ missao, titulo, porEnviar }: { missao?: MissaoResponse; titulo: string; porEnviar: number }) {
  return <header className="inspector-cabeca">
    <div>
      <p className="inspector-kicker">{missao ? `Missão ${missao.referencia ?? ''}` : 'Dados locais'}</p>
      <h2>{titulo}</h2>
      {missao && <p>{[missao.parcela?.nomeFazenda, missao.parcela?.nomeParcela].filter(Boolean).join(' · ')}</p>}
    </div>
    {porEnviar > 0 ? <Selo tom="milho">Guardado neste dispositivo · {plural(porEnviar, 'envio por fazer', 'envios por fazer')}</Selo> : <Selo tom="folha">Tudo enviado</Selo>}
  </header>
}

/** Fotografia do servidor: o conteúdo exige sessão, por isso não serve um <img src> directo. */
export function FotoServidor({ missaoId, anexoId, legenda }: { missaoId: string; anexoId: string; legenda: string }) {
  const [url, setUrl] = useState('')
  useEffect(() => {
    const c = new AbortController()
    let criado = ''
    campo.conteudoEvidencia(missaoId, anexoId, { signal: c.signal }).then((b) => { if (!c.signal.aborted) { criado = URL.createObjectURL(b); setUrl(criado) } }).catch(() => { /* fica só a legenda */ })
    return () => { c.abort(); if (criado) URL.revokeObjectURL(criado) }
  }, [missaoId, anexoId])
  return url ? <img src={url} alt={legenda} /> : <Icone nome="camera" tamanho={24} />
}

export function FotoLocal({ ficheiro, legenda }: { ficheiro: Blob; legenda: string }) {
  const [url, setUrl] = useState('')
  useEffect(() => { const u = URL.createObjectURL(ficheiro); setUrl(u); return () => URL.revokeObjectURL(u) }, [ficheiro])
  return url ? <img src={url} alt={legenda} /> : null
}
