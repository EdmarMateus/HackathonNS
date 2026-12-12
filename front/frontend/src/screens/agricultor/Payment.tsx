import { useState } from 'react'
import { FlowLayout } from '../../components/layout/FlowLayout'
import type { PaymentStatus } from '../../types/app'
import { Icon } from '../../components/ui/Icon'
import { ApiError, apolicesApi } from '../../services/api'
import type { ApoliceResponse } from '../../services/api'
import { formatAoa } from '../../lib/format'

type Props = {
  apolice: ApoliceResponse | null
  onApoliceChange: (apolice: ApoliceResponse) => void
  status: PaymentStatus
  setStatus: (value: PaymentStatus) => void
  onBack: () => void
  onNext: () => void
  notify: (message: string) => void
}

/** Quinto passo: pagamento simulado. Com apólice real chama `pagamento-simulado`; sem ela fica só demonstrativo. */
export function Payment({ apolice, onApoliceChange, status, setStatus, onBack, onNext, notify }: Props) {
  const [paying, setPaying] = useState(false)
  const [error, setError] = useState('')
  const paid = status === 'done' || apolice?.estado === 'Activa'

  async function confirmar() {
    if (!apolice) { setStatus('done'); notify('Pagamento confirmado com sucesso'); return }
    setPaying(true)
    setError('')
    try {
      const updated = await apolicesApi.pagarSimulado(apolice.id)
      onApoliceChange(updated)
      setStatus('done')
      notify(`Apólice ${updated.numero} ${updated.estadoNome.toLowerCase()}`)
    } catch (err) {
      setStatus('failed')
      setError(err instanceof ApiError ? err.message : 'Pagamento não confirmado.')
    } finally {
      setPaying(false)
    }
  }

  return <FlowLayout title="Pagamento" subtitle={apolice ? `Passo 5 de 5 • Apólice ${apolice.numero}` : 'Passo 5 de 5 • Apólice digital'} step={5} onBack={onBack} onNext={onNext} nextLabel="Acompanhar apólice"><section className="payment-card white-card"><small>Valor a pagar</small><strong className="amount">{apolice ? formatAoa(apolice.premioTotal) : '27.686 AOA'}</strong><div className="payment-grid"><span>Entidade<strong>01128</strong></span><span>Referência<strong>912 044 581</strong></span></div><div className="payment-info">Pedido push enviado para <b>Unitel Money 923 ••• 789</b> • ou pague por Multicaixa Express</div><div className="payment-steps"><span className={status !== 'pending' || paid ? 'done' : 'active'}><Icon name="check" size={17} /><small>Referência<br />gerada</small></span><i /><span className={paid ? 'done' : ''}><Icon name="radio" size={17} /><small>Pendente</small></span><i /><span className={paid ? 'done' : ''}><Icon name="check" size={17} /><small>Confirmado<br />(webhook)</small></span></div><button className="primary-button" onClick={confirmar} disabled={paying || paid}><Icon name="zap" size={14} /> {paying ? 'A confirmar…' : paid ? 'Pagamento confirmado' : 'Simular pagamento confirmado'}</button><button className="danger-button" onClick={() => setStatus('failed')} disabled={paying || paid}><Icon name="xCircle" size={14} /> Testar falha / timeout</button>{status === 'failed' && <p className="error-text">{error || 'Pagamento não confirmado. Tente novamente ou mude o método.'}</p>}</section></FlowLayout>
}
