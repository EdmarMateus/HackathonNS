import type { AreaOriginal, Parcela, UnidadeArea } from '../api/tipos'
import { arredondar } from './formato'

/**
 * Unidades de área (P5). O back guarda sempre hectares (4 casas); a unidade introduzida é só para mostrar.
 * 1 km² = 100 ha; 1 ha = 10 000 m². Mesmas regras que o value object Area do domínio.
 */
export const UNIDADES: { valor: UnidadeArea; nome: string; sigla: string }[] = [
  { valor: 'ha', nome: 'hectares (ha)', sigla: 'ha' },
  { valor: 'm2', nome: 'm² (metros quadrados)', sigla: 'm²' },
  { valor: 'km2', nome: 'km² (quilómetros quadrados)', sigla: 'km²' },
]
export const AREA_MAXIMA_HA = 100_000

export const sigla = (u: UnidadeArea) => UNIDADES.find((x) => x.valor === u)?.sigla ?? 'ha'

export function paraHectares(valor: number, unidade: UnidadeArea) {
  const ha = unidade === 'm2' ? valor / 10_000 : unidade === 'km2' ? valor * 100 : valor
  return arredondar(ha, 4)
}

/** Até 4 casas, vírgula decimal, sem zeros à direita: 0.0234 → "0,0234"; 250 → "250". */
export function numeroArea(n: number) {
  const [i, d] = String(arredondar(Math.abs(n), 4)).split('.')
  return `${n < 0 ? '-' : ''}${i.replace(/\B(?=(\d{3})+(?!\d))/g, ' ')}${d ? `,${d}` : ''}`
}

/** "2,5 km² = 250 ha" (ou só "2 ha"). */
export function textoConversao(valor: number, unidade: UnidadeArea) {
  const ha = paraHectares(valor, unidade)
  return unidade === 'ha' ? `${numeroArea(ha)} ha` : `${numeroArea(valor)} ${sigla(unidade)} = ${numeroArea(ha)} ha`
}

/** Erro de validação da área em linguagem simples, ou ''. */
export function erroArea(valor: number, unidade: UnidadeArea, livreHa?: number) {
  if (!(valor > 0)) return 'Indique a área (ex.: 2,5).'
  const ha = paraHectares(valor, unidade)
  if (ha <= 0) return 'A área é demasiado pequena (menos de 1 m²).'
  if (ha > AREA_MAXIMA_HA) return `A área não pode passar ${numeroArea(AREA_MAXIMA_HA)} ha. Confirme o valor e a unidade.`
  if (livreHa != null && ha > livreHa + 1e-9) return `A soma das parcelas passa a área da fazenda: só restam ${numeroArea(livreHa)} ha.`
  return ''
}

/** Área de uma fazenda/parcela para mostrar: na unidade original quando não é ha ("2,5 km² = 250 ha"). */
export function areaLegivel(x: { areaHectares: number; areaOriginal?: AreaOriginal }) {
  const o = x.areaOriginal
  return o && o.unidade !== 'ha' ? o.texto : `${numeroArea(x.areaHectares)} ha`
}

/** Culturas da parcela (com o campo antigo como reserva: 100% da cultura principal). */
export function culturasDe(p: Parcela) {
  return p.culturas?.length ? p.culturas : [{
    id: '', cultura: p.cultura, culturaNome: p.culturaNome, campanha: p.campanha ?? '', percentagemArea: 100,
    areaHa: p.areaHectares, areaOriginal: p.areaOriginal ?? { valor: p.areaHectares, unidade: 'ha' as const, sigla: 'ha', hectares: p.areaHectares, texto: `${numeroArea(p.areaHectares)} ha` },
    temApolice: false,
  }]
}
