import type { Fazenda } from '../../api/tipos'
import { Icone } from '../../componentes/Icone'

export function MapaCarteira({ fazendas, provincia }: { fazendas: Fazenda[]; provincia?: string }) {
  const localizadas = fazendas.filter((f) => f.localizacao.latitude != null && f.localizacao.longitude != null && (!provincia || f.localizacao.provinciaNome === provincia))
  const pontos = localizadas.length ? localizadas : fazendas.filter((f) => !provincia || f.localizacao.provinciaNome === provincia)
  const lats = pontos.map((f) => f.localizacao.latitude ?? 0), lons = pontos.map((f) => f.localizacao.longitude ?? 0)
  const minLat = Math.min(...lats), maxLat = Math.max(...lats), minLon = Math.min(...lons), maxLon = Math.max(...lons)
  return <div className="mapa-carteira" role="img" aria-label={`Mapa esquemático de ${pontos.length} fazendas${provincia ? ` em ${provincia}` : ''}`}>
    <span className="mapa-carteira-estrada estrada-a" /><span className="mapa-carteira-estrada estrada-b" />
    {pontos.slice(0, 36).map((f, i) => {
      const temCoordenadas = f.localizacao.latitude != null && f.localizacao.longitude != null
      const lat = f.localizacao.latitude ?? 0
      const lon = f.localizacao.longitude ?? 0
      const x = temCoordenadas && maxLon !== minLon ? 12 + ((lon - minLon) / (maxLon - minLon)) * 76 : 10 + ((i * 37) % 80)
      const y = temCoordenadas && maxLat !== minLat ? 12 + ((maxLat - lat) / (maxLat - minLat)) * 76 : 14 + ((i * 29) % 68)
      return <span key={f.id} className="mapa-carteira-ponto" style={{ left: `${x}%`, top: `${y}%` }} title={f.nome} />
    })}
    <span className="mapa-carteira-pin"><Icone nome="localizacao" tamanho={17} /></span>
    <span className="mapa-carteira-etiqueta"><Icone nome="localizacao" tamanho={14} /> {provincia ?? (pontos[0]?.localizacao.provinciaNome ?? 'Angola')} · {pontos.length} fazendas</span>
  </div>
}
