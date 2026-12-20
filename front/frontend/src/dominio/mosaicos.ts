/** Mosaicos de mapa (Web Mercator): endereços e posição em píxeis, partilhados pelo mapa da lavra e pelo minimapa. */
import type { Vertice } from './geometria'

export const MAPA_RUAS = import.meta.env.VITE_MAPA_RUAS || 'https://tile.openstreetmap.org/{z}/{x}/{y}.png'
export const MAPA_SATELITE = import.meta.env.VITE_MAPA_SATELITE || 'https://server.arcgisonline.com/ArcGIS/rest/services/World_Imagery/MapServer/tile/{z}/{y}/{x}'
/** Zoom máximo com imagem. No piloto, a Esri só tem satélite até ao 17 (escala de 100 m); acima disso devolve um aviso em vez da imagem. */
export const ZOOM_MAX_SATELITE = 17
export const ZOOM_MAX_RUAS = 19
export const LADO = 256

/** Píxeis do mundo inteiro neste zoom, com origem no canto noroeste. */
export function paraPixeis(p: Vertice, zoom: number) {
  const mundo = LADO * 2 ** zoom
  const sen = Math.sin((p.lat * Math.PI) / 180)
  return { x: ((p.lon + 180) / 360) * mundo, y: (0.5 - Math.log((1 + sen) / (1 - sen)) / (4 * Math.PI)) * mundo }
}

export type Mosaico = { url: string; dx: number; dy: number }
/** Mosaicos à volta do centro; dx e dy são a distância do canto de cada um ao centro, em píxeis. */
export function mosaicosEmVolta(centro: Vertice, zoom: number, modelo: string, colunas = 2, linhas = 1): Mosaico[] {
  const c = paraPixeis(centro, zoom), n = 2 ** zoom
  const cx = Math.floor(c.x / LADO), cy = Math.floor(c.y / LADO)
  const lista: Mosaico[] = []
  for (let y = cy - linhas; y <= cy + linhas; y++) for (let x = cx - colunas; x <= cx + colunas; x++) {
    if (y < 0 || y >= n) continue
    const url = modelo.replace('{z}', String(zoom)).replace('{x}', String(((x % n) + n) % n)).replace('{y}', String(y))
    lista.push({ url, dx: Math.round(x * LADO - c.x), dy: Math.round(y * LADO - c.y) })
  }
  return lista
}
