import type { ReactNode } from 'react'
import { ScreenHeader } from './ScreenHeader'

type Props = {
  children: ReactNode
  title: string
  subtitle?: string
  step: number
  onBack: () => void
  /** Sem `onNext` o rodapé não aparece (ex.: cotação recusada tem as suas próprias saídas). */
  onNext?: () => void
  nextLabel?: string
  nextDisabled?: boolean
}

/** Estrutura das cinco telas de contratação, com botão inferior consistente. */
export function FlowLayout({ children, title, subtitle, step, onBack, onNext, nextLabel = 'Continuar', nextDisabled }: Props) {
  return (
    <div className="screen-content flow-content">
      <ScreenHeader title={title} subtitle={subtitle} step={step} onBack={onBack} />
      {children}
      {onNext && <div className="flow-footer">
        <button className="primary-button" onClick={onNext} disabled={nextDisabled}>{nextLabel}<span>→</span></button>
      </div>}
    </div>
  )
}
