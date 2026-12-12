import { useId, type ReactNode } from 'react'

type Props = {
  rotulo: string
  valor: string
  onMudar: (v: string) => void
  tipo?: string
  erro?: string
  ajuda?: ReactNode
  prefixo?: string
  sufixo?: string
  autoComplete?: string
  inputMode?: 'decimal' | 'numeric' | 'text' | 'tel'
  min?: string
  max?: string
  obrigatorio?: boolean
}

/** Campo com rótulo visível, ajuda e erro ligados por aria-describedby. */
export function Campo({ rotulo, valor, onMudar, tipo = 'text', erro, ajuda, prefixo, sufixo, autoComplete, inputMode, min, max, obrigatorio }: Props) {
  const id = useId()
  const descricao = [ajuda && `${id}-a`, erro && `${id}-e`].filter(Boolean).join(' ') || undefined
  return (
    <div className={`campo${erro ? ' com-erro' : ''}`}>
      <label htmlFor={id}>{rotulo}</label>
      <div className="campo-caixa">
        {prefixo && <span className="campo-adorno">{prefixo}</span>}
        <input id={id} type={tipo} value={valor} onChange={(e) => onMudar(e.target.value)} aria-invalid={!!erro} aria-describedby={descricao} autoComplete={autoComplete} inputMode={inputMode} min={min} max={max} required={obrigatorio} />
        {sufixo && <span className="campo-adorno">{sufixo}</span>}
      </div>
      {ajuda && <p id={`${id}-a`} className="campo-ajuda">{ajuda}</p>}
      {erro && <p id={`${id}-e`} className="campo-erro">{erro}</p>}
    </div>
  )
}

export function Seleccao({ rotulo, valor, onMudar, opcoes, ajuda, erro }: { rotulo: string; valor: string; onMudar: (v: string) => void; opcoes: { valor: string; nome: string }[]; ajuda?: ReactNode; erro?: string }) {
  const id = useId()
  return (
    <div className={`campo${erro ? ' com-erro' : ''}`}>
      <label htmlFor={id}>{rotulo}</label>
      <div className="campo-caixa"><select id={id} value={valor} onChange={(e) => onMudar(e.target.value)} aria-describedby={ajuda || erro ? `${id}-a` : undefined} aria-invalid={!!erro}>{opcoes.map((o) => <option key={o.valor} value={o.valor}>{o.nome}</option>)}</select></div>
      {(ajuda || erro) && <p id={`${id}-a`} className={erro ? 'campo-erro' : 'campo-ajuda'}>{erro || ajuda}</p>}
    </div>
  )
}

/** Lê "1,5" ou "1.5" como número. */
export const lerNumero = (s: string) => Number(String(s).replace(/\s/g, '').replace(',', '.'))
