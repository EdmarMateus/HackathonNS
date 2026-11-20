type Props = { name: string; detail: string; primary?: boolean }

export function Station({ name, detail, primary }: Props) {
  return <div className="station-row"><div className="station-icon">◉</div><div><strong>{name}</strong><small>{detail}</small></div><em>{primary ? 'Principal' : 'Alternativa'}</em></div>
}
