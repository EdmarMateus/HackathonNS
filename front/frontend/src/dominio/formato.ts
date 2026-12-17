/**
 * Formatação determinística, igual à do backend (FormatacaoExtensions):
 * "27 686,40 AOA", "4,2%", "44 mm", "01/12/2026". Não depende do locale do browser.
 */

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
  const r = arredondar(n)
  const [i, d] = Math.abs(r).toFixed(2).split('.')
  return `${r < 0 ? '-' : ''}${agrupar(i)}${casas ? `,${d}` : ''}${ESPACO}AOA`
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
  return `${String(dt.getDate()).padStart(2, '0')}/${String(dt.getMonth() + 1).padStart(2, '0')}/${dt.getFullYear()}`
}

/** "01/12/2026 09:30" para instantes (DateTime). */
export function dataHora(iso: string | null | undefined) {
  if (!iso) return '—'
  const dt = new Date(iso)
  if (Number.isNaN(dt.getTime())) return iso
  return `${data(iso)} ${String(dt.getHours()).padStart(2, '0')}:${String(dt.getMinutes()).padStart(2, '0')}`
}

/** Hoje no fuso local como `YYYY-MM-DD`. */
export function hoje() {
  return somarDias(isoLocal(new Date()), 0)
}

function isoLocal(d: Date) {
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`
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
