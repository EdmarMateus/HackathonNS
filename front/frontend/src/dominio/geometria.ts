/** Geometria da lavra: ponto ou polígono em GeoJSON [longitude, latitude]. A área e as regras que decidem são as do servidor. */
export type Vertice = { lat: number; lon: number }

const RAIO_M = 6_371_008.8
const rad = (g: number) => (g * Math.PI) / 180

/** Área em hectares (projecção local equirretangular, suficiente para uma lavra). 0 com menos de 3 pontos. */
export function areaHa(v: Vertice[]): number {
  if (v.length < 3) return 0
  const lat0 = rad(v.reduce((s, p) => s + p.lat, 0) / v.length)
  const xy = v.map((p) => [RAIO_M * rad(p.lon - v[0].lon) * Math.cos(lat0), RAIO_M * rad(p.lat - v[0].lat)])
  const dobro = xy.reduce((s, [x, y], i) => { const [x2, y2] = xy[(i + 1) % xy.length]; return s + x * y2 - x2 * y }, 0)
  return Math.abs(dobro) / 2 / 10_000
}

/** Meio dos cantos: onde fica a fazenda registada com a primeira parcela. */
export function centroDe(v: Vertice[]): Vertice {
  const media = (f: (p: Vertice) => number) => Number((v.reduce((s, p) => s + f(p), 0) / v.length).toFixed(6))
  return { lat: media((p) => p.lat), lon: media((p) => p.lon) }
}

/** Um vértice é um ponto; três ou mais são um polígono fechado. Nulo com 0 ou 2. */
export function paraGeoJson(v: Vertice[]) {
  const c = v.map((p) => [Number(p.lon.toFixed(6)), Number(p.lat.toFixed(6))])
  if (v.length === 1) return { type: 'Point' as const, coordinates: c[0] }
  if (v.length < 3) return null
  return { type: 'Polygon' as const, coordinates: [[...c, c[0]]] }
}

/** Lê o GeoJSON guardado na parcela; vazio se não houver ou não for legível. */
export function deGeoJson(texto?: string | null): Vertice[] {
  if (!texto) return []
  try {
    const g = JSON.parse(texto) as { type?: string; coordinates?: unknown }
    const ponto = (c: unknown): Vertice => { const [lon, lat] = c as number[]; return { lat, lon } }
    if (g.type === 'Point') return [ponto(g.coordinates)]
    if (g.type === 'Polygon') return (g.coordinates as unknown[][])[0].slice(0, -1).map(ponto)
  } catch { /* ilegível: desenha-se de novo */ }
  return []
}

/** Contornos das três províncias do piloto (GET /catalogos/limites-piloto): os mesmos com que a API aceita a parcela. */
export interface LimitesPiloto { features: { properties: { provincia: string }; geometry: { type: 'Polygon'; coordinates: number[][][] } }[] }

/** Província do piloto onde o ponto cai; vazio se ficar fora das três. */
export function provinciaEm(p: Vertice, limites: LimitesPiloto): string {
  return limites.features.find((f) => {
    const anel = f.geometry.coordinates[0]
    let dentro = false
    for (let i = 0, j = anel.length - 1; i < anel.length; j = i++) {
      const [xi, yi] = anel[i], [xj, yj] = anel[j]
      if (yi > p.lat !== yj > p.lat && p.lon < ((xj - xi) * (p.lat - yi)) / (yj - yi) + xi) dentro = !dentro
    }
    return dentro
  })?.properties.provincia ?? ''
}

export const FORA_DO_PILOTO = 'Fora da zona coberta pelo piloto'

/** Uma parcela só se simula com o contorno marcado (um ponto não chega). */
export const temPoligono = (geoJson?: string | null) => deGeoJson(geoJson).length > 2
