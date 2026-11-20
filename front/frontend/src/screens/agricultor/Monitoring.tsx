import { ScreenHeader } from '../../components/layout/ScreenHeader'
import { TimelineItem } from '../../components/domain/TimelineItem'
import { RainScale } from '../../components/ui/RainScale'

type Props = { onBack: () => void; onNext: () => void }

/** Acompanhamento das fases e qualidade dos dados recebidos. */
export function Monitoring({ onBack, onNext }: Props) {
  return <div className="screen-content"><ScreenHeader title="A minha lavra" subtitle="Monitorização • Apólice #NS-2026–0041" onBack={onBack} /><span className="preliminary floating-pill">• Dado preliminar</span><section className="timeline-card white-card"><div className="section-title">Fases da campanha</div><TimelineItem color="green" title="Estabelecimento" detail="Concluída • P30 final 52 mm" date="01/12 → 38/12/2026" /><TimelineItem color="orange" title="Floração" detail="Ativa • dia 24 de 30 • ≤ 64 mm" date="28/01 → 26/02/2027" /><TimelineItem color="gray" title="Enchimento" detail="Futura • abre em 16 dias" date="08/03 → 06/04/2027" /></section><section className="chart-card white-card"><div className="section-title">Chuva diária • Floração ≤ 64,0 mm <span className="orange-dot" /></div><div className="bar-chart">{[30, 42, 22, 70, 44, 20, 58, 31, 12, 48, 37, 65, 28, 54, 30, 17].map((height, index) => <i key={index} style={{ height: `${height}px` }} className={index === 13 ? 'orange' : ''} />)}</div><RainScale value={64} /></section><section className="realtime-card"><strong>Situação dos Dados em Tempo Real</strong><div><span className="orange-dot" /> P30 preliminar • próxima atualização em 6h</div></section><div className="flow-footer"><button className="primary-button" onClick={onNext}>Abrir Dossier de Indemnização <span>→</span></button></div></div>
}
