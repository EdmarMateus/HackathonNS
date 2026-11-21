import type { ReactNode } from 'react'
import { ScreenHeader } from './ScreenHeader'

type Props = {
  children: ReactNode
  title: string
  subtitle?: string
  step: number
  onBack: () => void
  onNext: () => void
  nextLabel?: string
}

/** Estrutura das cinco telas de contratação, com botão inferior consistente. */
export function FlowLayout({ children, title, subtitle, step, onBack, onNext, nextLabel = 'Continuar' }: Props) {
  return (
    <div className="screen-content flow-content">
      <ScreenHeader title={title} subtitle={subtitle} step={step} onBack={onBack} />
      {children}
      <div className="flow-footer">
        <button className="primary-button" onClick={onNext}>{nextLabel}<span>→</span></button>
      </div>
    </div>
  )
}
