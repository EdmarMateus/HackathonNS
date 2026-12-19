/** Mapa para marcar a lavra: um toque marca o ponto; no modo contorno, cada toque junta um canto. */
import { useEffect, useRef } from 'react'
import * as L from 'leaflet'
import 'leaflet/dist/leaflet.css'
import type { Vertice } from '../dominio/geometria'

const RUAS = import.meta.env.VITE_MAPA_RUAS || 'https://tile.openstreetmap.org/{z}/{x}/{y}.png'
const SATELITE = import.meta.env.VITE_MAPA_SATELITE || 'https://server.arcgisonline.com/ArcGIS/rest/services/World_Imagery/MapServer/tile/{z}/{y}/{x}'
const COR = '#f2b134'

export function MapaParcela({ vertices, centro, modo, onMudar }: { vertices: Vertice[]; centro: Vertice; modo: 'ponto' | 'contorno'; onMudar: (v: Vertice[]) => void }) {
  const caixa = useRef<HTMLDivElement>(null)
  const mapa = useRef<L.Map | null>(null)
  const desenho = useRef<L.LayerGroup | null>(null)
  // O mapa só se cria uma vez: o toque lê sempre os valores mais recentes daqui.
  const actual = useRef({ vertices, modo, onMudar })
  useEffect(() => { actual.current = { vertices, modo, onMudar } })

  useEffect(() => {
    if (!caixa.current) return
    const m = L.map(caixa.current).setView([centro.lat, centro.lon], vertices.length ? 15 : 12)
    const ruas = L.tileLayer(RUAS, { maxZoom: 19, attribution: '© OpenStreetMap' })
    const satelite = L.tileLayer(SATELITE, { maxZoom: 19, attribution: 'Imagem © Esri, Maxar, Earthstar Geographics' }).addTo(m)
    L.control.layers({ Satélite: satelite, Mapa: ruas }, undefined, { collapsed: false }).addTo(m)
    L.control.scale({ imperial: false }).addTo(m)
    desenho.current = L.layerGroup().addTo(m)
    m.on('click', (e: L.LeafletMouseEvent) => {
      const { vertices: v, modo: tipo, onMudar: mudar } = actual.current
      const novo = { lat: e.latlng.lat, lon: e.latlng.lng }
      mudar(tipo === 'ponto' ? [novo] : [...v, novo])
    })
    if (vertices.length > 2) m.fitBounds(L.latLngBounds(vertices.map((p) => [p.lat, p.lon])), { padding: [40, 40] })
    mapa.current = m
    return () => { m.stop(); m.remove(); mapa.current = null }
    // O mapa só se cria uma vez; o efeito seguinte desloca-o quando o centro muda.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [])

  const primeiro = useRef(centro)
  useEffect(() => {
    if (centro === primeiro.current) return
    mapa.current?.setView([centro.lat, centro.lon], Math.max(mapa.current.getZoom(), 15), { animate: false })
  }, [centro])

  useEffect(() => {
    const g = desenho.current
    if (!g) return
    g.clearLayers()
    const pontos = vertices.map((p) => [p.lat, p.lon] as [number, number])
    if (pontos.length > 2) L.polygon(pontos, { color: COR, weight: 3, fillOpacity: 0.25 }).addTo(g)
    else if (pontos.length === 2) L.polyline(pontos, { color: COR, weight: 3 }).addTo(g)
    pontos.forEach((p) => L.circleMarker(p, { radius: 7, color: '#fff', weight: 2, fillColor: COR, fillOpacity: 1 }).addTo(g))
  }, [vertices])

  return <div ref={caixa} className="mapa-parcela" role="application" aria-label="Mapa para marcar a lavra. Pode também escrever as coordenadas em baixo." />
}
