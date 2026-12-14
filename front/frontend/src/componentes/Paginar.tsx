import type { ReactNode } from 'react'
import { usePaginar } from '../hooks/usePaginar'

/** Versão em componente (para usar dentro de render props, onde não se pode chamar hooks). */
export function Paginado<T>({ lista, passo, children }: { lista: T[]; passo?: number; children: (visiveis: T[]) => ReactNode }) {
  const { visiveis, mais } = usePaginar(lista, passo)
  return <>{children(visiveis)}{mais}</>
}
