import { FlowLayout } from '../../components/layout/FlowLayout'
import { Station } from '../../components/domain/Station'
import { Icon } from '../../components/ui/Icon'

type Props = { onBack: () => void; onNext: () => void }

/** Segundo passo: parcela, área segurada e estação meteorológica. */
export function Parcel({ onBack, onNext }: Props) {
  return <FlowLayout title="Parcela & Estação" subtitle="Área, localização e estação meteorológica" step={2} onBack={onBack} onNext={onNext} nextLabel="Confirmar parcela e simular"><section className="map-card white-card"><div className="map-preview"><span className="coordinate">WGS84 • -15.0172, 13.5766</span><div className="map-zone" /><div className="pin pin-one"><Icon name="mapPin" size={13} /></div><div className="pin pin-two"><Icon name="mapPin" size={13} /></div><span className="map-label one">Humpata-02</span><span className="map-label two">Lubango-01</span><small>Toque para mover o pin</small></div><div className="area-row"><span>Área da parcela</span><strong>5,0 ha</strong></div><div className="capital-row"><span>Capital Segurado</span><strong>500.000 AOA</strong></div><small className="muted-center">100.000 AOA por hectare • limite 20 ha</small></section><section className="station-card white-card"><div className="section-title">Unidade Meteorológica Atribuída <span className="status-badge">✓ Elegível</span></div><Station name="Lubango-01 • NAMET" detail="Estação principal • a 4,5 km" primary /><Station name="CHIRPS v3 • célula 0,05°" detail="Fonte alternativa homologada • a 5,5 km" /></section></FlowLayout>
}
