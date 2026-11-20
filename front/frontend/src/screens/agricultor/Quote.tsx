import { FlowLayout } from '../../components/layout/FlowLayout'
import { QuoteLine } from '../../components/domain/QuoteLine'

type Props = { onBack: () => void; onNext: () => void }

/** Quarto passo: cotação explicada e risco de base antes da aceitação. */
export function Quote({ onBack, onNext }: Props) {
  return <FlowLayout title="Cotação & Consentimentos" subtitle="Resumo da cotação" step={4} onBack={onBack} onNext={onNext} nextLabel="Aceitar e pagar 27.686 AOA"><section className="quote-card white-card"><div className="quote-context">⌁ Milho Sequeiro • 5,0 ha <span>Capital 500.000 AOA</span></div><QuoteLine label="Prémio Puro" detail="Substituição do risco (4,2%)" value="21.000 AOA" /><QuoteLine label="Margem / Custos" detail="Gestão, dados e distribuição" value="5.880 AOA" /><QuoteLine label="Impostos / Encargos" detail="Imposto de selo e taxa de supervisão" value="806 AOA" /><div className="total-line"><span>◌ Total a Pagar</span><strong>27.686 AOA</strong></div><div className="validity">◷ Cotação válida por <strong>47:58:26</strong> • Alterações de área, cultura, local ou data exigem nova aceitação.</div></section><section className="risk-card"><strong>⚠ Atenção ao Risco de Base</strong><div className="risk-illustration"><span>☁<br />▥</span><b>8 km</b><span>☼</span></div><p>O pagamento depende do dado de chuva medido na estação Lubango-01 (ou regra CHIRPS contratada).</p></section></FlowLayout>
}
