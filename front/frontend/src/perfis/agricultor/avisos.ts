import type { Notificacao } from '../../api/tipos'

/**
 * Leituras diárias de chuva ("Chuva de dd/mm") não são marcos: agrupam-se num
 * resumo por semana. Marcos (primeira leitura, fase fecha, decisão, pagamento,
 * aviso GGPEN, recusa) ficam um a um e são os únicos que dão toast.
 */
const LEITURA_DIARIA = /^Chuva de \d{2}\/\d{2}/

export const eLeituraDiaria = (n: Notificacao) => n.tipo === 'AlertaChuva' && LEITURA_DIARIA.test(n.titulo)
export const eMarco = (n: Notificacao) => !eLeituraDiaria(n)

export type GrupoAvisos = {
  chave: string
  principal: Notificacao
  /** Leituras agrupadas (vazio para marcos). */
  itens: Notificacao[]
  lida: boolean
  quando: string
}

/** Semana ISO-ish (segunda-feira) da data local de Luanda, para agrupar leituras. */
function segunda(iso: string) {
  const d = new Date(iso)
  const dia = (d.getUTCDay() + 6) % 7
  const s = new Date(Date.UTC(d.getUTCFullYear(), d.getUTCMonth(), d.getUTCDate() - dia))
  return s.toISOString().slice(0, 10)
}

/** Lista ordenada do mais recente para o mais antigo, com leituras agrupadas por semana. */
export function agruparAvisos(lista: Notificacao[]): GrupoAvisos[] {
  const ordenadas = [...lista].sort((a, b) => b.criadaEm.localeCompare(a.criadaEm))
  const grupos: GrupoAvisos[] = []
  const porSemana = new Map<string, GrupoAvisos>()
  for (const n of ordenadas) {
    if (!eLeituraDiaria(n)) { grupos.push({ chave: n.id, principal: n, itens: [], lida: n.lida, quando: n.criadaEm }); continue }
    const k = `${n.apoliceId ?? ''}|${segunda(n.criadaEm)}`
    const g = porSemana.get(k)
    if (g) { g.itens.push(n); g.lida = g.lida && n.lida; continue }
    const novo: GrupoAvisos = { chave: `sem-${k}`, principal: n, itens: [n], lida: n.lida, quando: n.criadaEm }
    porSemana.set(k, novo)
    grupos.push(novo)
  }
  return grupos
}
