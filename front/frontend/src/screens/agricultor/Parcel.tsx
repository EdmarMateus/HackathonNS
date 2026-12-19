import { useEffect, useState } from 'react'
import { FlowLayout } from '../../components/layout/FlowLayout'
import { Station } from '../../components/domain/Station'
import { Icon } from '../../components/ui/Icon'
import { catalogosApi, fazendasApi, parcelasApi, produtosApi } from '../../services/api'
import type { CulturaCatalogoApi, FazendaResponse, ParcelaResponse, ProdutoResponse, ZonaParcelaResponse } from '../../services/api'
import { formatAoa } from '../../lib/format'

type Props = {
  parcelaId: string
  onSelectParcela: (id: string) => void
  onBack: () => void
  onNext: () => void
}

/** Segundo passo: parcela, área segurada, cultura e unidade meteorológica da API. */
export function Parcel({ parcelaId, onSelectParcela, onBack, onNext }: Props) {
  const [parcelas, setParcelas] = useState<ParcelaResponse[]>([])
  const [fazendas, setFazendas] = useState<FazendaResponse[]>([])
  const [culturas, setCulturas] = useState<CulturaCatalogoApi[]>([])
  const [produtos, setProdutos] = useState<ProdutoResponse[]>([])
  const [zona, setZona] = useState<ZonaParcelaResponse | null>(null)
  const [loading, setLoading] = useState(true)

  useEffect(() => {
    const controller = new AbortController()
    Promise.all([
      parcelasApi.listar(undefined, { signal: controller.signal }).catch(() => [] as ParcelaResponse[]),
      fazendasApi.listar({ signal: controller.signal }).catch(() => [] as FazendaResponse[]),
      catalogosApi.culturas({ signal: controller.signal }).catch(() => [] as CulturaCatalogoApi[]),
      produtosApi.listar({ signal: controller.signal }).catch(() => [] as ProdutoResponse[]),
    ]).then(([pList, fList, cList, prodList]) => {
      setParcelas(pList)
      setFazendas(fList)
      setCulturas(cList)
      setProdutos(prodList)
      if (!parcelaId && pList[0]?.id) onSelectParcela(pList[0].id)
      setLoading(false)
    })
    return () => controller.abort()
  }, [])

  const effectiveId = parcelaId || parcelas[0]?.id || ''
  const parcela = parcelas.find((p) => p.id === effectiveId) ?? null
  const fazenda = parcela ? fazendas.find((f) => f.id === parcela.fazendaId) ?? null : fazendas[0] ?? null
  const produto = parcela ? produtos.find((p) => p.cultura === parcela.cultura && p.activo) : produtos[0]

  useEffect(() => {
    if (!effectiveId) { setZona(null); return }
    parcelasApi.zona(effectiveId).then(setZona).catch(() => setZona(null))
  }, [effectiveId])

  const areaHa = parcela?.areaHectares ?? 5.0
  const capitalHa = produto?.capitalPorHectare ?? 250000
  const capitalTotal = areaHa * capitalHa
  const lat = fazenda?.localizacao?.latitude ?? -14.917
  const lon = fazenda?.localizacao?.longitude ?? 13.493

  return (
    <FlowLayout title="Parcela & Estação" subtitle="Área, localização e estação meteorológica" step={2} onBack={onBack} onNext={onNext} nextLabel="Confirmar parcela e simular">
      {parcelas.length > 0 && (
        <section className="quote-params white-card">
          <label className="field">
            <span>Parcela registada ({culturas.length > 0 ? `${culturas.length} culturas disponíveis` : 'API'})</span>
            <div className="input-wrap">
              <select value={effectiveId} onChange={(e) => onSelectParcela(e.target.value)} disabled={loading}>
                {parcelas.map((p) => (
                  <option key={p.id} value={p.id}>
                    {p.nome} • {p.culturaNome} • {p.areaHectares.toLocaleString('pt-BR')} ha
                  </option>
                ))}
              </select>
            </div>
          </label>
        </section>
      )}

      <section className="map-card white-card">
        <div className="map-preview">
          <span className="coordinate">WGS84 • {lat.toFixed(4)}, {lon.toFixed(4)}</span>
          <div className="map-zone" />
          <div className="pin pin-one"><Icon name="mapPin" size={13} /></div>
          <div className="pin pin-two"><Icon name="mapPin" size={13} /></div>
          <span className="map-label one">{fazenda?.localizacao?.municipio ?? 'Fazenda'}</span>
          <span className="map-label two">{zona?.fontePrincipal ?? 'Estação / Grelha'}</span>
          <small>{fazenda ? `${fazenda.nome} • ${fazenda.localizacao?.provinciaNome ?? ''}` : 'Localização da fazenda'}</small>
        </div>
        <div className="area-row"><span>Área da parcela</span><strong>{areaHa.toLocaleString('pt-BR', { minimumFractionDigits: 1, maximumFractionDigits: 2 })} ha</strong></div>
        <div className="capital-row"><span>Capital Segurado</span><strong>{formatAoa(capitalTotal)}</strong></div>
        <small className="muted-center">{formatAoa(capitalHa)} por hectare • {parcela?.culturaNome ?? produto?.culturaNome ?? 'Milho'}</small>
      </section>

      <section className="station-card white-card">
        <div className="section-title">
          Unidade Meteorológica Atribuída
          <span className="status-badge">{zona ? (zona.podeContratar ? '✓ Elegível' : '⚠ Verificar') : '✓ Elegível'}</span>
        </div>
        <Station name={zona?.fontePrincipal ? `${zona.fontePrincipal} • ${zona.provinciaNome}` : 'INAMET / CHIRPS v3'} detail={`Fonte principal • ${zona?.estadoCoberturaNome ?? 'Cobertura activa'}`} primary />
        <Station name="CHIRPS • Copernicus • ECMWF • ERA5" detail="Confirmação cruzada (dispara com ≥ 2 fontes)" />
      </section>
    </FlowLayout>
  )
}
