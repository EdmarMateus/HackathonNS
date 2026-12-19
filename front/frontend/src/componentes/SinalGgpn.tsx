/** Sinal GGPN (Anexo A.5): confirma, ou não, o evento medido pelo INAMET. Nunca muda o valor. */
import type { SinalGgpn as Sinal } from '../api/openapi-tipos'
import { Icone } from './Icone'

const ESTADOS = {
  Concorda: ['badge-folha', 'certo', 'concorda'],
  NaoConcorda: ['badge-laterite', 'aviso', 'não concorda'],
  SemDados: ['badge-neutro', 'info', 'sem dados'],
} as const

export function SinalGgpn({ s }: { s?: Sinal | null }) {
  if (!s) return null
  const [classe, icone, nome] = ESTADOS[s.estado ?? 'SemDados']
  return <span className="sinal-ggpn"><span className={`badge ${classe}`}><Icone nome={icone} tamanho={16} />{nome}</span> {s.texto}</span>
}
