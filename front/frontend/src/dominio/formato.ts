/**
 * Formatação igual à do backend (FormatacaoExtensions): "27 686,40 AOA", "4,2%", "44 mm", "01/12/2026".
 * Dinheiro com Intl.NumberFormat('pt-AO', AOA); datas e horas sempre no fuso Africa/Luanda,
 * qualquer que seja o fuso do dispositivo.
 */

export const FUSO = 'Africa/Luanda'

const DINHEIRO = new Intl.NumberFormat('pt-AO', { style: 'currency', currency: 'AOA', currencyDisplay: 'code', minimumFractionDigits: 2, maximumFractionDigits: 2 })
const DINHEIRO_SEM_CASAS = new Intl.NumberFormat('pt-AO', { style: 'currency', currency: 'AOA', currencyDisplay: 'code', minimumFractionDigits: 0, maximumFractionDigits: 0 })
const PARTES_LUANDA = new Intl.DateTimeFormat('en-GB', { timeZone: FUSO, year: 'numeric', month: '2-digit', day: '2-digit', hour: '2-digit', minute: '2-digit', hourCycle: 'h23' })

/** Componentes de um instante no fuso de Luanda. */
function emLuanda(dt: Date) {
  const p = Object.fromEntries(PARTES_LUANDA.formatToParts(dt).map((x) => [x.type, x.value]))
  return { ano: p.year, mes: p.month, dia: p.day, hora: p.hour, minuto: p.minute }
}

const ESPACO = ' ' // espaço inseparável entre milhares, para "27 686" não partir a linha

function agrupar(inteiro: string) {
  return inteiro.replace(/\B(?=(\d{3})+(?!\d))/g, ESPACO)
}

/** Arredonda a 2 casas, meio para cima (MidpointRounding.AwayFromZero). */
export function arredondar(valor: number, casas = 2) {
  const f = 10 ** casas
  return Math.sign(valor) * Math.round(Math.abs(valor) * f + Number.EPSILON * f) / f
}

/** 500000 → "500 000"; 806.4 → "806,40" (sem casas se for inteiro, como o back). */
export function valor(n: number) {
  const r = arredondar(n)
  const negativo = r < 0 ? '-' : ''
  const abs = Math.abs(r)
  if (Number.isInteger(abs)) return negativo + agrupar(String(abs))
  const [i, d = ''] = abs.toFixed(2).split('.')
  return `${negativo}${agrupar(i)},${d}`
}

/** Valor monetário sempre com 2 casas: "27 686,40 AOA". */
export function aoa(n: number, { casas = true }: { casas?: boolean } = {}) {
  // Arredonda antes (meio para cima, como o back) e normaliza o espaço para o inseparável.
  return (casas ? DINHEIRO : DINHEIRO_SEM_CASAS).format(arredondar(n, casas ? 2 : 0)).replace(/[\u202f ]/g, ESPACO)
}

/** Fracção → percentagem: 0.042 → "4,2%". */
export function percentagem(fraccao: number) {
  return `${String(arredondar(fraccao * 100, 2)).replace('.', ',')}%`
}

/** 44 → "44 mm"; 12.5 → "12,5 mm". */
export function mm(n: number) {
  const r = arredondar(n, 1)
  const [i, d] = String(Math.abs(r)).split('.')
  return `${r < 0 ? '-' : ''}${agrupar(i)}${d ? `,${d}` : ''}${ESPACO}mm`
}

/** Número com 1 casa no máximo, sem unidade ("44", "12,5"). */
export function numero(n: number) {
  return mm(n).replace(`${ESPACO}mm`, '')
}

/** Contagem legível com a forma singular/plural fornecida pelo ecrã. */
export function plural(n: number, singular: string, plural: string) {
  return `${numero(n)} ${n === 1 ? singular : plural}`
}

/** "2026-12-01" ou ISO completo → "01/12/2026" (sem passar por Date nas datas simples). */
export function data(iso: string | null | undefined) {
  if (!iso) return '—'
  if (/^\d{4}-\d{2}-\d{2}$/.test(iso)) {
    const [a, m, d] = iso.split('-')
    return `${d}/${m}/${a}`
  }
  const dt = new Date(iso)
  if (Number.isNaN(dt.getTime())) return iso
  const l = emLuanda(dt)
  return `${l.dia}/${l.mes}/${l.ano}`
}

/** "01/12/2026 09:30" para instantes (DateTime). */
export function dataHora(iso: string | null | undefined) {
  if (!iso) return '—'
  const dt = new Date(iso)
  if (Number.isNaN(dt.getTime())) return iso
  const l = emLuanda(dt)
  return `${l.dia}/${l.mes}/${l.ano} ${l.hora}:${l.minuto}`
}

/** Hoje em Luanda como `YYYY-MM-DD`. */
export function hoje(agora = new Date()) {
  const l = emLuanda(agora)
  return `${l.ano}-${l.mes}-${l.dia}`
}

/** Soma dias a uma data `YYYY-MM-DD`, em UTC para não sofrer com mudanças de hora. */
export function somarDias(dataIso: string, dias: number) {
  const [a, m, d] = dataIso.slice(0, 10).split('-').map(Number)
  const t = new Date(Date.UTC(a, m - 1, d + dias))
  return t.toISOString().slice(0, 10)
}

/** Diferença em dias inteiros (b − a). */
export function diasEntre(a: string, b: string) {
  const ms = Date.parse(`${b.slice(0, 10)}T00:00:00Z`) - Date.parse(`${a.slice(0, 10)}T00:00:00Z`)
  return Math.round(ms / 86_400_000)
}

/** Equivalência sempre dada ao agricultor: litros por m² e baldes de 10 L. */
export function equivalencia(milimetros: number) {
  const baldes = arredondar(milimetros / 10, 1)
  return `${numero(milimetros)} litros de água em cada metro quadrado (cerca de ${numero(baldes)} ${baldes === 1 ? 'balde' : 'baldes'} de 10 litros)`
}
