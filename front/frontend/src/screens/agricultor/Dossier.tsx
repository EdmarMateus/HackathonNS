import { ScreenHeader } from '../../components/layout/ScreenHeader'
import { ProofRow } from '../../components/domain/ProofRow'

type Props = { onBack: () => void; onNext: () => void; notify: (message: string) => void }

/** Dossier de indemnização com explicação do cálculo e recibo. */
export function Dossier({ onBack, onNext, notify }: Props) {
  return <div className="screen-content"><ScreenHeader title="Pagamentos" subtitle="Indemnizações e recibos" onBack={onBack} /><section className="indemnity-card"><small>◷ Indemnização Aprovada</small><strong>50.000 AOA</strong><span>Seca Moderada • P30 = 52 mm</span><div><b>SIN–2027–0007</b><b>Fase Estabelecimento</b><b>Pago</b></div></section><section className="proof-card white-card"><div className="section-title">Como chegámos a este valor</div><ProofRow title="Janela fechada" detail="Estabelecimento • 01/12 a 30/12/2026" /><ProofRow title="Chuva apurada" detail="52 mm • 40%–50% do capital da fase" /><ProofRow title="Sem duplicidade de eventos" detail="Nenhuma janela sobreposta já paga" /><ProofRow title="Pagamento enviado" detail="Unitel Money • TX-UM-88412097" /><div className="formula">500.000 × 20% (fase) × 50% (faixa) = <strong>50.000 AOA</strong></div></section><section className="receipt-row white-card"><span>▣ <strong>Unitel Money • 923 ••• 789</strong><small>TX UM-88412097 • 02/01/2027 11:02</small></span><button onClick={() => notify('Recibo preparado para download')}>▧ Recibo</button></section><div className="flow-footer"><button className="primary-button" onClick={onNext}>Apoio e preferências <span>→</span></button></div></div>
}
