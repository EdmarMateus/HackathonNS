import type { Screen } from '../types/app'

/** Atalhos principais que aparecem na barra inferior da app. */
export const navItems: Array<{ screen: Screen; icon: string; label: string }> = [
  { screen: 1, icon: '⌂', label: 'Início' },
  { screen: 4, icon: '☷', label: 'Simular' },
  { screen: 7, icon: '♧', label: 'Chuva' },
  { screen: 8, icon: '▣', label: 'Pagamentos' },
  { screen: 9, icon: '☺', label: 'Apoio' },
]
