/** Formatação partilhada para valores do seguro (AOA, %, datas, mm). */

const aoa = new Intl.NumberFormat('pt-BR', { minimumFractionDigits: 0, maximumFractionDigits: 2 })
const pct = new Intl.NumberFormat('pt-BR', { maximumFractionDigits: 2 })

/** 27686.4 → "27.686,4 AOA" */
export const formatAoa = (value: number) => `${aoa.format(value)} AOA`

/** Fracção → percentagem: 0.042 → "4,2%" */
export const formatPercent = (fraction: number) => `${pct.format(fraction * 100)}%`

/** 12.5 → "12,5 mm" */
export const formatMm = (value: number) => `${pct.format(value)} mm`

/** "2026-12-01" → "01/12/2026", sem passar por Date (evita desvios de fuso). */
export function formatDate(dateOnly: string) {
  const [year, month, day] = dateOnly.slice(0, 10).split('-')
  return year && month && day ? `${day}/${month}/${year}` : dateOnly
}

/** Hoje no fuso local, no formato `YYYY-MM-DD`. */
export function todayDateOnly() {
  const now = new Date()
  const offset = now.getTimezoneOffset() * 60_000
  return new Date(now.getTime() - offset).toISOString().slice(0, 10)
}
