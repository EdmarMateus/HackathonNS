import { useEffect, useRef, type ReactNode } from 'react'
import { Icone } from './Icone'

/**
 * Diálogo de confirmação acessível (substitui window.confirm): <dialog> modal,
 * foco preso pelo browser, Esc fecha, foco volta ao botão que o abriu.
 * O foco inicial fica em "Cancelar" (a opção segura).
 */
export function DialogoConfirmar({ aberto, titulo, children, confirmar, onConfirmar, onCancelar, ocupado, perigo }: {
  aberto: boolean
  titulo: string
  children: ReactNode
  confirmar: string
  onConfirmar: () => void
  onCancelar: () => void
  ocupado?: boolean
  perigo?: boolean
}) {
  const ref = useRef<HTMLDialogElement>(null)
  const cancelar = useRef<HTMLButtonElement>(null)
  const origem = useRef<Element | null>(null)
  useEffect(() => {
    const d = ref.current
    if (!d) return
    if (aberto && !d.open) {
      origem.current = document.activeElement
      d.showModal()
      cancelar.current?.focus()
    } else if (!aberto && d.open) {
      d.close()
      ;(origem.current as HTMLElement | null)?.focus?.()
    }
  }, [aberto])
  return (
    <dialog ref={ref} className="dialogo" aria-labelledby="dialogo-titulo" onCancel={(e) => { e.preventDefault(); if (!ocupado) onCancelar() }}>
      <h2 id="dialogo-titulo">{titulo}</h2>
      <div className="dialogo-corpo">{children}</div>
      <div className="dialogo-accoes">
        <button className={`botao${perigo ? ' botao-perigo' : ''}`} onClick={onConfirmar} disabled={ocupado}>{ocupado ? 'A enviar…' : confirmar}</button>
        <button ref={cancelar} className="botao botao-sec" onClick={onCancelar} disabled={ocupado}><Icone nome="cruz" tamanho={18} /> Cancelar</button>
      </div>
    </dialog>
  )
}
