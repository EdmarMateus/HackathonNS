import type { Screen } from '../types/app'

/** Atalhos principais que aparecem na barra inferior da app. */
export const navItems: Array<{ screen: Screen; label: string }> = [
  { screen: 1, label: 'Início' },
  { screen: 4, label: 'Simular' },
  { screen: 7, label: 'Chuva' },
  { screen: 8, label: 'Pagamentos' },
  { screen: 9, label: 'Apoio' },
]
