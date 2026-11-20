import { Icon } from '../ui/Icon'

type Props = { name: string; detail: string; primary?: boolean }

export function Station({ name, detail, primary }: Props) {
  return <div className="station-row"><div className="station-icon"><Icon name="radio" size={14} /></div><div><strong>{name}</strong><small>{detail}</small></div><em>{primary ? 'Principal' : 'Alternativa'}</em></div>
}
