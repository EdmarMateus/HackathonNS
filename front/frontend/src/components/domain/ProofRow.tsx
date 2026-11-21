type Props = { title: string; detail: string }

export function ProofRow({ title, detail }: Props) {
  return <div className="proof-row"><i>✓</i><span><strong>{title}</strong><small>{detail}</small></span></div>
}
