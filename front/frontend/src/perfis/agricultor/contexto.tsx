import { createContext, useContext, useRef, useState, type ReactNode } from 'react'
import { api } from '../../api'
import type { Agricultor, Apolice, Fazenda, Notificacao, Parcela } from '../../api/tipos'
import { usePedido, usePolling, type Pedido } from '../../hooks/usePedido'
import { useSessao } from '../../estado/sessao'
import { dadosMudaram, mostrarToast } from '../../estado/dados'
import { useModo } from '../../estado/modo'

export type DadosAgricultor = { agricultor: Agricultor; fazendas: Fazenda[]; parcelas: Parcela[]; apolices: Apolice[] }

type Ctx = {
  pedido: Pedido<DadosAgricultor>
  /** Apólice em foco: activa, senão a aguardar pagamento, senão a mais recente. */
  apoliceActual: Apolice | null
  fazendaDe: (parcelaId: string) => Fazenda | undefined
  parcelaDe: (parcelaId: string) => Parcela | undefined
  naoLidas: number
  ultimaNotificacao: Notificacao | null
}

const Contexto = createContext<Ctx | null>(null)

export function useAgricultor() {
  const c = useContext(Contexto)
  if (!c) throw new Error('useAgricultor fora do ProvedorAgricultor')
  return c
}

const ORDEM: Record<string, number> = { Activa: 0, AguardaPagamento: 1, Encerrada: 2, Cotada: 3, Recusada: 4 }

export function ProvedorAgricultor({ children }: { children: ReactNode }) {
  const { agricultorId } = useSessao()
  const { contingencia } = useModo()
  const pedido = usePedido<DadosAgricultor>(agricultorId ? async (signal) => {
    const [agricultor, fazendas, apolices] = await Promise.all([api.agricultor(agricultorId, { signal }), api.fazendas(agricultorId, { signal }), api.apolices(agricultorId, { signal })])
    const parcelas = (await Promise.all(fazendas.map((f) => api.parcelas(f.id, { signal })))).flat()
    return { agricultor, fazendas, parcelas, apolices }
  } : null, [agricultorId])

  const [notif, setNotif] = useState<{ naoLidas: number; ultima: Notificacao | null }>({ naoLidas: 0, ultima: null })
  const vistas = useRef<{ chave: string; ids: Set<string> } | null>(null)

  // Notificações em tempo real: polling de 4 s só com a página visível; toast para as novas.
  usePolling(async (signal) => {
    if (!agricultorId) return
    const lista = await api.notificacoes(agricultorId, undefined, { signal })
    const chave = `${agricultorId}|${contingencia}`
    const novas = vistas.current?.chave === chave ? lista.filter((n) => !vistas.current!.ids.has(n.id)) : []
    vistas.current = { chave, ids: new Set(lista.map((n) => n.id)) }
    const ordenadas = [...lista].sort((a, b) => b.criadaEm.localeCompare(a.criadaEm))
    setNotif({ naoLidas: lista.filter((n) => !n.lida).length, ultima: ordenadas[0] ?? null })
    if (novas.length) {
      novas.slice(0, 2).forEach((n) => mostrarToast({ titulo: n.titulo, texto: n.mensagem, tom: n.tipo === 'ApoliceRecusada' ? 'laterite' : n.tipo === 'Indemnizacao' ? 'folha' : 'chuva' }))
      dadosMudaram()
    }
  }, 4000, !!agricultorId)

  const d = pedido.dados
  const apoliceActual = d?.apolices.length ? [...d.apolices].sort((a, b) => (ORDEM[a.estado] - ORDEM[b.estado]) || b.dataAdesao.localeCompare(a.dataAdesao))[0] : null
  const parcelaDe = (id: string) => d?.parcelas.find((p) => p.id === id)
  const fazendaDe = (id: string) => d?.fazendas.find((f) => f.id === parcelaDe(id)?.fazendaId)

  return <Contexto.Provider value={{ pedido, apoliceActual, fazendaDe, parcelaDe, naoLidas: notif.naoLidas, ultimaNotificacao: notif.ultima }}>{children}</Contexto.Provider>
}
