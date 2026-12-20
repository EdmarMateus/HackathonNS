/** Marcar a lavra: contorno ou só um ponto, com "onde estou", desfazer, limpar e coordenadas escritas. Usado na fazenda e na parcela. */
import { useMemo, useRef, useState } from 'react'
import type { CulturasProvinciaResponse } from '../api/openapi-tipos'
import { areaHa, FORA_DO_PILOTO, provinciaEm, type LimitesPiloto, type Vertice } from '../dominio/geometria'
import { numero } from '../dominio/formato'
import { Icone } from './Icone'
import { MapaParcela } from './MapaParcela'

export type ModoMapa = 'contorno' | 'ponto'
const MODOS: [ModoMapa, string][] = [['contorno', 'Contorno'], ['ponto', 'Só um ponto']]

export function MarcarNoMapa({ vertices, onMudar, modo, onModo, limites, semLimites, provincia, ofertas }: {
  vertices: Vertice[]; onMudar: (v: Vertice[]) => void
  modo: ModoMapa
  /** Sem esta função não se escolhe o modo (a fazenda é sempre um ponto). */
  onModo?: (m: ModoMapa) => void
  limites?: LimitesPiloto; semLimites: boolean
  /** Província onde o mapa abre. */
  provincia?: string
  ofertas?: CulturasProvinciaResponse[]
}) {
  const [centro, setCentro] = useState<Vertice | null>(vertices.length === 1 ? vertices[0] : null)
  const [coordenadas, setCoordenadas] = useState('')
  const [aviso, setAviso] = useState('')
  const outro = useRef<Vertice[]>([]) // o que estava marcado no outro modo: trocar não apaga o contorno
  const estacoes = useMemo(() => (ofertas ?? []).flatMap((o) => o.estacoes ?? []).map((e) => ({ nome: (e.nome ?? '').replace(' (virtual)', ''), lat: e.latitude ?? 0, lon: e.longitude ?? 0, virtual: !!e.virtual })), [ofertas])
  const ponto = modo === 'ponto'

  function mudar(v: Vertice[]) { setAviso(''); onMudar(ponto ? v.slice(-1) : v) }
  function trocar(m: ModoMapa) {
    if (m === modo) return
    const guardado = outro.current
    outro.current = vertices
    setAviso(''); onModo?.(m); onMudar(guardado)
  }
  function dentro(p: Vertice) {
    if (!limites || provinciaEm(p, limites)) return true
    setAviso(FORA_DO_PILOTO); return false
  }
  function juntar() {
    const [lat, lon] = coordenadas.split(/[;\s]+|,(?=\s*-?\d+\.\d)/).filter(Boolean).map((x) => Number(x.replace(',', '.')))
    if (!Number.isFinite(lat) || !Number.isFinite(lon) || Math.abs(lat) > 90 || Math.abs(lon) > 180) { setAviso('Escreva a latitude e a longitude, por exemplo: -14.1200, 16.4300'); return }
    const p = { lat, lon }
    if (!dentro(p)) return
    setCoordenadas(''); setCentro(p); mudar([...vertices, p])
  }
  function ondeEstou() {
    const falhou = () => setAviso('Não foi possível obter a localização. Toque no mapa ou escreva as coordenadas.')
    if (!navigator.geolocation) { falhou(); return }
    navigator.geolocation.getCurrentPosition(({ coords }) => {
      const p = { lat: coords.latitude, lon: coords.longitude }
      if (!dentro(p)) return
      setAviso(''); setCentro(p)
      if (ponto) mudar([p]) // no contorno só se aproxima o mapa: os cantos marcam-se à volta
    }, falhou, { enableHighAccuracy: true, timeout: 15000 })
  }

  return <div className="marcar-mapa">
    <div className="linha mapa-accoes">
      {onModo && <div className="mapa-modos" role="group" aria-label="Como marcar">{MODOS.map(([m, nome]) => <button key={m} type="button" aria-pressed={modo === m} onClick={() => trocar(m)}>{nome}</button>)}</div>}
      <button type="button" className="botao-texto" onClick={ondeEstou}><Icone nome="localizacao" tamanho={16} /> Onde estou</button>
      {!ponto && <button type="button" className="botao-texto" disabled={!vertices.length} onClick={() => mudar(vertices.slice(0, -1))}>Desfazer</button>}
      <button type="button" className="botao-texto" disabled={!vertices.length} onClick={() => mudar([])}>Limpar</button>
    </div>
    <MapaParcela vertices={vertices} onMudar={mudar} onFora={() => setAviso(FORA_DO_PILOTO)} limites={limites} provincia={provincia} estacoes={estacoes} centro={centro} />
    {aviso && <p className="estado estado-erro" role="alert">{aviso}</p>}
    {semLimites && <p className="estado estado-aviso" role="status">Os limites das províncias não carregaram. A zona é confirmada ao guardar.</p>}
    <p role="status" className="mapa-estado">{vertices.length === 0 ? ponto ? 'Toque no mapa para marcar o ponto.' : 'Toque em cada canto da lavra.'
      : ponto ? `Ponto marcado: ${vertices[0].lat.toFixed(4)}, ${vertices[0].lon.toFixed(4)}.`
        : vertices.length < 3 ? `${vertices.length} de pelo menos 3 cantos.` : `Área medida: cerca de ${numero(areaHa(vertices))} ha.`}</p>
    <div className="linha mapa-coordenadas"><label className="campo"><span>Coordenadas (latitude, longitude)</span><input value={coordenadas} onChange={(e) => setCoordenadas(e.target.value)} placeholder="-14.1200, 16.4300" /></label><button type="button" className="botao botao-sec" disabled={!coordenadas.trim()} onClick={juntar}>{ponto ? 'Marcar ponto' : 'Juntar canto'}</button></div>
  </div>
}
