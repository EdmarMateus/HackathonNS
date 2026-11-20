import type { Language } from '../../types/app'

type Props = {
  language: Language
  setLanguage: (value: Language) => void
}

/** Barra visual do telemóvel. O idioma fica numa linha própria para não cobrir o cabeçalho. */
export function StatusBar({ language, setLanguage }: Props) {
  return (
    <div className="status-bar">
      <span>10:42</span>
      <span className="dynamic-island" />
      <span className="status-icons">⌁ ◔ ▰</span>
      <div className="language-switch" aria-label="Escolher idioma">
        <button className={language === 'PT' ? 'active' : ''} onClick={() => setLanguage('PT')}>PT</button>
        <button className={language === 'EN' ? 'active' : ''} onClick={() => setLanguage('EN')}>EN</button>
      </div>
    </div>
  )
}
