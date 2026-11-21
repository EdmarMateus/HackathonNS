import { Icon } from '../ui/Icon'
import { LanguageSwitch } from '../ui/LanguageSwitch'

type Props = {
  eyebrow?: string
  title: string
  subtitle?: string
  step?: number
  onBack?: () => void
}
/** Cabeçalho comum. Centralizar esta peça evita pequenas diferenças entre telas. */
export function ScreenHeader({ eyebrow, title, subtitle, step, onBack }: Props) {
  return (
    <header className="screen-header">
      <div className="header-row">
        {onBack ? <button className="back-button" onClick={onBack} aria-label="Voltar"><Icon name="arrowLeft" size={18} /></button> : <div className="brand-mark"><Icon name="umbrella" size={17} /></div>}
        <div className="header-copy">
          {eyebrow && <span className="eyebrow">{eyebrow}</span>}
          <h1>{title}</h1>
          {subtitle && <p>{subtitle}</p>}
        </div>
        <div className="header-actions"><LanguageSwitch />{!onBack && <button className="round-action" aria-label="Notificações"><Icon name="bell" size={16} /></button>}</div>
      </div>
      {step && <>
        <div className="step-caption">Nova cobertura • Passo {step} de 5</div>
        <div className="progress-track" aria-label={`Passo ${step} de 5`}>
          {[1, 2, 3, 4, 5].map((part) => <span key={part} className={part <= step ? 'complete' : ''} />)}
        </div>
      </>}
    </header>
  )
}
