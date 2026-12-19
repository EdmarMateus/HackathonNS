/** Peças comuns dos ecrãs do Inspector: fila local, ligação, progresso, mapa e fotografias. */
import { useEffect, useState, type ReactNode } from 'react'
import { Link } from 'react-router'
import { campo } from '../../api/servicos'
import type { MissaoResponse, PassoMissao } from '../../api/openapi-tipos'
import { Icone } from '../../componentes/Icone'
import { filaCampo, type ItemFila, type OperacaoCampo } from '../../campo/fila'
import { dadosMudaram } from '../../estado/dados'
import { plural } from '../kit'

export const ETAPAS: { slug: string; nome: string; passo: PassoMissao }[] = [
  { slug: 'detalhe', nome: 'Detalhe da missão', passo: 'DetalheMissao' },
  { slug: 'preparacao', nome: 'Preparação da visita', passo: 'PreparacaoVisita' },
  { slug: 'visita', nome: 'Visita de campo', passo: 'VisitaCampo' },
  { slug: 'evidencias', nome: 'Evidências', passo: 'Evidencias' },
  { slug: 'relatorio', nome: 'Relatório', passo: 'Relatorio' },
  { slug: 'complementos', nome: 'Complementos', passo: 'Complementos' },
]

export const rotaMissao = (id: string, slug = 'detalhe') => `/inspector/missoes/${id}${slug === 'detalhe' ? '' : `/${slug}`}`

/** Missão aberta por último neste separador: é para ela que o menu lateral aponta. */
const CHAVE_ULTIMA = 'cadelabs.inspector.missao'
export function ultimaMissao(): string | null {
  try { return sessionStorage.getItem(CHAVE_ULTIMA) } catch { return null }
}
export function lembrarMissao(id: string | null) {
  try { if (id) sessionStorage.setItem(CHAVE_ULTIMA, id); else sessionStorage.removeItem(CHAVE_ULTIMA) } catch { /* sem armazenamento: o menu usa a missão prioritária */ }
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

/** Desenho ilustrativo (não é a planta real); as coordenadas e a ligação ao mapa são as da fazenda. */
export function MapaMissao({ missao }: { missao: MissaoResponse }) {
  const l = missao.parcela?.localizacao
  const temPonto = l?.latitude != null && l?.longitude != null
  return <div className="inspector-mapa">
    <svg viewBox="0 0 790 285" preserveAspectRatio="xMidYMid slice" aria-hidden="true">
      <g className="mapa-linhas"><path d="M0 60 790 -60M0 130 790 10M0 200 790 80M0 270 790 150M0 340 790 220M60 0 300 285M220 0 460 285M540 0 780 285M-100 0 140 285" /></g>
      <g className="mapa-talhoes"><path d="M140 45c50-14 80-2 118 18l-22 58c-40 22-78 6-114-30z" /><path d="M600 60c30-34 90-30 126-8v60c-40 12-90 6-128-2z" /><path d="M505 225c10-44 70-44 126-36v62c-30 26-90 18-128 10z" /></g>
      <g className="mapa-estradas"><path d="M-10 268 800 28M440 -10 590 295" /></g>
    </svg>
    <span className="inspector-mapa-pino"><Icone nome="localizacao" tamanho={18} /></span>
    <span className="inspector-mapa-nome"><Icone nome="navegar" tamanho={16} /><strong>{missao.parcela?.nomeFazenda ?? 'Fazenda'}</strong></span>
    {temPonto
      ? <a className="inspector-mapa-ligacao" href={`https://www.openstreetmap.org/?mlat=${l!.latitude}&mlon=${l!.longitude}#map=15/${l!.latitude}/${l!.longitude}`} target="_blank" rel="noreferrer">{l!.latitude!.toFixed(4)}, {l!.longitude!.toFixed(4)} · abrir no mapa</a>
      : <span className="inspector-mapa-ligacao">Fazenda sem coordenadas registadas</span>}
  </div>
}

/** Progresso da missão: os estados vêm do servidor (`passos`). */
export function Progresso({ missao, actual }: { missao: MissaoResponse; actual?: string }) {
  return <aside className="bloco inspector-progresso">
    <p className="inspector-kicker">Progresso da missão</p>
    <ol>{ETAPAS.map((e, i) => {
      const passo = missao.passos?.find((p) => p.passo === e.passo)
      const feito = passo?.estado === 'Concluido'
      const aqui = e.slug === actual
      return <li key={e.slug} className={aqui ? 'activo' : feito ? 'concluido' : ''}>
        <Link to={rotaMissao(missao.id!, e.slug)} aria-current={aqui ? 'step' : undefined}>
          <span>{feito && !aqui ? <Icone nome="certo" tamanho={22} /> : i + 1}</span><strong>{e.nome}</strong><small>{passo?.estadoNome ?? 'Por iniciar'}</small>
        </Link>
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
