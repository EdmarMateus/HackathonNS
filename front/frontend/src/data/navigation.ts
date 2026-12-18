export type NavScreen = 1 | 4 | 7 | 8 | 9

/** Atalhos principais que aparecem na barra inferior da app. */
export const navItems: Array<{ screen: NavScreen; label: string }> = [
  { screen: 1, label: 'Início' },
  { screen: 4, label: 'Simular' },
  { screen: 7, label: 'Clima' },
  { screen: 8, label: 'Pagamentos' },
  { screen: 9, label: 'Apoio' },
]
