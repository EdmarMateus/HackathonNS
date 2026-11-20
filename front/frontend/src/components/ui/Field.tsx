type Props = {
  label: string
  value: string
  onChange: (value: string) => void
  valid?: boolean
  hint?: string
  prefix?: string
}

/** Campo pequeno e reutilizável dos formulários do agricultor. */
export function Field({ label, value, onChange, valid, hint, prefix }: Props) {
  return <label className="field"><span>{label} {valid && <em>✓ Válido</em>}</span><div className="input-wrap">{prefix && <b>{prefix}</b>}<input value={value} onChange={(event) => onChange(event.target.value)} /></div>{hint && <small>{hint}</small>}</label>
}
