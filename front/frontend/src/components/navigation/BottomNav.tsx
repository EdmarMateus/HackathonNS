import { navItems } from '../../data/navigation'
import type { Screen } from '../../types/app'
import { Icon } from '../ui/Icon'

type Props = { screen: Screen; onNavigate: (screen: number) => void }

/** Navegação rápida para as áreas que já estão disponíveis no protótipo. */
const iconMap = { 1: 'home', 4: 'sliders', 7: 'cloudRain', 8: 'wallet', 9: 'help' } as const

export function BottomNav({ screen, onNavigate }: Props) {
  return <nav className="bottom-nav">{navItems.map((item) => <button key={item.screen} className={screen === item.screen ? 'active' : ''} onClick={() => onNavigate(item.screen)}><span><Icon name={iconMap[item.screen]} size={15} /></span><small>{item.label}</small></button>)}</nav>
}
