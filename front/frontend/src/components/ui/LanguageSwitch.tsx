import { useState } from 'react'
import type { Language } from '../../types/app'

/** Selector de idioma colocado no cabeçalho da aplicação, fora da área de sistema. */
export function LanguageSwitch() {
  const [language, setLanguage] = useState<Language>('PT')
  return <div className="language-switch" aria-label="Escolher idioma"><button className={language === 'PT' ? 'active' : ''} onClick={() => setLanguage('PT')}>PT</button><button className={language === 'EN' ? 'active' : ''} onClick={() => setLanguage('EN')}>EN</button></div>
}
