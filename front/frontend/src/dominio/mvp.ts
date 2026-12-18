/**
 * Âmbito do MVP: 3 províncias, respectivos municípios/regiões e 4 culturas.
 * Serve apenas para tipagem e salvaguarda dos seletores; a fonte de verdade é a API (/api/v1/catalogos/provincias e /api/v1/culturas).
 */
import type { Cultura, Provincia } from '../api/openapi-tipos'

export interface ProvinciaCatalogoItem {
  codigo: Provincia
  nome: string
  capital?: string
  municipios?: string[]
  suportada?: boolean
}

export interface CatalogoProvinciasDetalhado {
  versao?: string
  provincias?: ProvinciaCatalogoItem[]
}

export const PROVINCIAS_MVP: Provincia[] = ['CuanzaSul', 'Huila', 'IcoloEBengo']

export const MUNICIPIOS_POR_PROVINCIA: Partial<Record<Provincia, string[]>> = {
  CuanzaSul: ['Calulo', 'Cela', 'Gabela', 'Mussende'],
  Huila: ['Caconda', 'Chipindo', 'Dongo', 'Libongue', 'Mapunda', 'Quipindo'],
  IcoloEBengo: ['Quiminha', 'Zango'],
}

export const CULTURAS_MVP: { codigo: Cultura; nome: string }[] = [
  { codigo: 'Mandioca', nome: 'Mandioca' },
  { codigo: 'Milho', nome: 'Milho' },
  { codigo: 'BatataDoce', nome: 'Batata-doce' },
  { codigo: 'Amendoim', nome: 'Ginguba' },
]

export function ehProvinciaMvp(codigo?: string | null): codigo is Provincia {
  return PROVINCIAS_MVP.includes(codigo as Provincia)
}

export function ehCulturaMvp(codigo?: string | null): codigo is Cultura {
  return CULTURAS_MVP.some((c) => c.codigo === codigo)
}

export function nomeCulturaMvp(codigo?: string | null, fallback?: string | null): string {
  const encontrada = CULTURAS_MVP.find((c) => c.codigo === codigo)
  return encontrada ? encontrada.nome : (fallback ?? codigo ?? '—')
}

export const PROVINCIAS_MVP_OPCOES: ProvinciaCatalogoItem[] = [
  { codigo: 'CuanzaSul', nome: 'Cuanza Sul', municipios: MUNICIPIOS_POR_PROVINCIA.CuanzaSul },
  { codigo: 'Huila', nome: 'Huíla', municipios: MUNICIPIOS_POR_PROVINCIA.Huila },
  { codigo: 'IcoloEBengo', nome: 'Icolo e Bengo', municipios: MUNICIPIOS_POR_PROVINCIA.IcoloEBengo },
]

export function municipiosDaProvincia(
  provincia: Provincia | '',
  catalogo?: ProvinciaCatalogoItem[],
): string[] {
  if (!provincia) return []
  const daApi = catalogo?.find((p) => p.codigo === provincia)?.municipios
  if (daApi && daApi.length > 0) return daApi
  return MUNICIPIOS_POR_PROVINCIA[provincia] ?? []
}
