import { navItems } from '../../data/navigation'
import type { Screen } from '../../types/app'

type Props = { screen: Screen; onNavigate: (screen: number) => void }

/** Navegação rápida para as áreas que já estão disponíveis no protótipo. */
export function BottomNav({ screen, onNavigate }: Props) {
  return <nav className="bottom-nav">{navItems.map((item) => <button key={item.screen} className={screen === item.screen ? 'active' : ''} onClick={() => onNavigate(item.screen)}><span>{item.icon}</span><small>{item.label}</small></button>)}</nav>
}
