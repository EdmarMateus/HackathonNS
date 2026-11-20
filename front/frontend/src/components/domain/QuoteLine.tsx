type Props = { label: string; detail: string; value: string }

export function QuoteLine({ label, detail, value }: Props) {
  return <div className="quote-line"><span><strong>{label}</strong><small>{detail}</small></span><b>{value}</b></div>
}
