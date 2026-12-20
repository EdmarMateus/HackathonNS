/** Mapa para marcar a parcela: cada toque junta um canto do contorno. Só aceita toques dentro das três províncias do piloto. */
import { useEffect, useRef } from 'react'
import * as L from 'leaflet'
import 'leaflet/dist/leaflet.css'
<<<<<<< HEAD
import { provinciaEm, type LimitesPiloto, type Vertice } from '../dominio/geometria'
import { PROVINCIAS_MVP_OPCOES } from '../dominio/mvp'
=======
import type { Vertice } from '../dominio/geometria'
import { MAPA_RUAS, MAPA_SATELITE } from '../dominio/mosaicos'
>>>>>>> front/ajustes

const COR = '#f2b134'
const CORES: Record<string, string> = { Huila: '#e4572e', CuanzaSul: '#2e86de', IcoloEBengo: '#9b59b6' }
const ANGOLA: L.LatLngTuple = [-12, 14.6]

export interface EstacaoNoMapa { nome: string; lat: number; lon: number; virtual: boolean }

/** Texto simples: um nome nunca é lido como HTML. */
function texto(t: string) { const e = document.createElement('span'); e.textContent = t; return e }

export function MapaParcela({ vertices, onMudar, onFora, limites, provincia, estacoes, centro }: {
  vertices: Vertice[]; onMudar: (v: Vertice[]) => void; onFora: () => void
  limites?: LimitesPiloto
  /** Província onde o mapa abre, se a parcela ainda não tiver contorno. */
  provincia?: string
  estacoes: EstacaoNoMapa[]
  /** Muda para deslocar o mapa (coordenadas escritas ou GPS). */
  centro: Vertice | null
}) {
  const caixa = useRef<HTMLDivElement>(null)
  const mapa = useRef<L.Map | null>(null)
  const fundo = useRef<L.LayerGroup | null>(null)
  const desenho = useRef<L.LayerGroup | null>(null)
  const marcas = useRef<L.LayerGroup | null>(null)
  const centroInicial = useRef(centro)
  // O mapa só se cria uma vez: o toque lê sempre os valores mais recentes daqui.
  const actual = useRef({ vertices, onMudar, onFora, limites })
  useEffect(() => { actual.current = { vertices, onMudar, onFora, limites } })

  useEffect(() => {
    if (!caixa.current) return
<<<<<<< HEAD
    const m = L.map(caixa.current, { minZoom: 6, maxBoundsViscosity: 1, doubleClickZoom: false }).setView(ANGOLA, 6)
    const ruas = L.tileLayer(RUAS, { maxZoom: 19, attribution: '© OpenStreetMap' })
    const satelite = L.tileLayer(SATELITE, { maxZoom: 19, attribution: 'Imagem © Esri, Maxar, Earthstar Geographics' }).addTo(m)
=======
    const m = L.map(caixa.current).setView([centro.lat, centro.lon], vertices.length ? 15 : 12)
    const ruas = L.tileLayer(MAPA_RUAS, { maxZoom: 19, attribution: '© OpenStreetMap' })
    const satelite = L.tileLayer(MAPA_SATELITE, { maxZoom: 19, attribution: 'Imagem © Esri, Maxar, Earthstar Geographics' }).addTo(m)
>>>>>>> front/ajustes
    L.control.layers({ Satélite: satelite, Mapa: ruas }, undefined, { collapsed: false }).addTo(m)
    L.control.scale({ imperial: false }).addTo(m)
    fundo.current = L.layerGroup().addTo(m)
    marcas.current = L.layerGroup().addTo(m)
    desenho.current = L.layerGroup().addTo(m)
    m.on('click', (e: L.LeafletMouseEvent) => {
      const a = actual.current
      const novo = { lat: e.latlng.lat, lon: e.latlng.lng }
      if (a.limites && !provinciaEm(novo, a.limites)) a.onFora()
      else a.onMudar([...a.vertices, novo])
    })
    mapa.current = m
    return () => { m.stop(); m.remove(); mapa.current = null }
  }, [])

  // Contornos com nome e cor, máscara cinzenta fora deles e mapa preso às três províncias.
  useEffect(() => {
    const g = fundo.current, m = mapa.current
    if (!g || !m || !limites) return
    g.clearLayers()
    const aneis = limites.features.map((f) => f.geometry.coordinates[0].map(([lon, lat]) => [lat, lon] as L.LatLngTuple))
    L.polygon([[[-60, -60], [-60, 80], [40, 80], [40, -60]], ...aneis], { stroke: false, fillColor: '#6b7280', fillOpacity: 0.6, interactive: false }).addTo(g)
    const todos = L.latLngBounds([])
    limites.features.forEach((f, i) => {
      const codigo = f.properties.provincia
      const p = L.polygon(aneis[i], { color: CORES[codigo] ?? '#fff', weight: 3, fill: false, interactive: false }).addTo(g)
      p.bindTooltip(texto(PROVINCIAS_MVP_OPCOES.find((x) => x.codigo === codigo)?.nome ?? codigo), { permanent: true, direction: 'center', className: 'mapa-provincia' })
      todos.extend(p.getBounds())
    })
    m.setMaxBounds(todos.pad(0.1))
  }, [limites])

  useEffect(() => {
    const m = mapa.current, v = actual.current.vertices
    if (!m) return
    if (v.length > 2) { m.fitBounds(L.latLngBounds(v.map((p) => [p.lat, p.lon])), { padding: [40, 40], maxZoom: 17, animate: false }); return }
    const anel = limites?.features.find((f) => f.properties.provincia === provincia)?.geometry.coordinates[0]
    if (anel && v.length === 0 && !centroInicial.current) m.fitBounds(L.latLngBounds(anel.map(([lon, lat]) => [lat, lon] as L.LatLngTuple)), { animate: false })
  }, [limites, provincia])

  useEffect(() => {
    if (centro) mapa.current?.setView([centro.lat, centro.lon], Math.max(mapa.current.getZoom(), 15), { animate: false })
  }, [centro])

  useEffect(() => {
    const g = desenho.current
    if (!g) return
    g.clearLayers()
    const pontos = vertices.map((p) => [p.lat, p.lon] as L.LatLngTuple)
    if (pontos.length > 2) L.polygon(pontos, { color: COR, weight: 3, fillOpacity: 0.25, interactive: false }).addTo(g)
    else if (pontos.length === 2) L.polyline(pontos, { color: COR, weight: 3, interactive: false }).addTo(g)
    pontos.forEach((p) => L.circleMarker(p, { radius: 7, color: '#fff', weight: 2, fillColor: COR, fillOpacity: 1, interactive: false }).addTo(g))
  }, [vertices])

  useEffect(() => {
    const g = marcas.current
    if (!g) return
    g.clearLayers()
    for (const e of estacoes) {
      const icon = L.divIcon({ className: `mapa-estacao ${e.virtual ? 'virtual' : 'medida'}`, iconSize: [16, 16] })
      L.marker([e.lat, e.lon], { icon, interactive: false, keyboard: false })
        .bindTooltip(texto(`${e.nome} · ${e.virtual ? 'virtual' : 'medida'}`), { permanent: true, direction: 'top', offset: [0, -8] }).addTo(g)
    }
  }, [estacoes])

  return <>
    <div ref={caixa} className="mapa-parcela" role="application" aria-label="Mapa para marcar a parcela. Pode também escrever as coordenadas em baixo." />
    <p className="mapa-legenda secundario pequeno"><span><i className="mapa-estacao medida" /> Estação INAMET medida</span><span><i className="mapa-estacao virtual" /> Estação virtual (série estimada)</span><span><i className="mapa-fora" /> Fora do piloto</span></p>
  </>
}
