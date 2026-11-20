import { FlowLayout } from '../../components/layout/FlowLayout'
import type { PaymentStatus } from '../../types/app'

type Props = { status: PaymentStatus; setStatus: (value: PaymentStatus) => void; onBack: () => void; onNext: () => void; notify: (message: string) => void }

/** Quinto passo: pagamento demonstrativo com estados de sucesso e timeout. */
export function Payment({ status, setStatus, onBack, onNext, notify }: Props) {
  return <FlowLayout title="Pagamento" subtitle="Passo 5 de 5 • Apólice digital" step={5} onBack={onBack} onNext={onNext} nextLabel="Acompanhar apólice"><section className="payment-card white-card"><small>Valor a pagar</small><strong className="amount">27.686 AOA</strong><div className="payment-grid"><span>Entidade<strong>01128</strong></span><span>Referência<strong>912 044 581</strong></span></div><div className="payment-info">Pedido push enviado para <b>Unitel Money 923 ••• 789</b> • ou pague por Multicaixa Express</div><div className="payment-steps"><span className={status !== 'pending' ? 'done' : 'active'}>◉<small>Referência<br />gerada</small></span><i /><span className={status === 'done' ? 'done' : ''}>◉<small>Pendente</small></span><i /><span className={status === 'done' ? 'done' : ''}>◉<small>Confirmado<br />(webhook)</small></span></div><button className="primary-button" onClick={() => { setStatus('done'); notify('Pagamento confirmado com sucesso') }}>ϟ {status === 'done' ? 'Pagamento confirmado' : 'Simular pagamento confirmado'}</button><button className="danger-button" onClick={() => setStatus('failed')}>♧ Testar falha / timeout</button>{status === 'failed' && <p className="error-text">Pagamento não confirmado. Tente novamente ou mude o método.</p>}</section></FlowLayout>
}
