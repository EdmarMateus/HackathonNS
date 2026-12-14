import { useState } from 'react'
import { plural } from '../dominio/formato'

/**
 * Listas longas (até milhares de linhas): mostra `passo` de cada vez, com
 * "Mostrar mais". Mais simples e acessível do que virtualizar uma tabela.
 */
export function usePaginar<T>(lista: T[], passo = 50) {
  const [n, setN] = useState(passo)
  const visiveis = lista.slice(0, n)
  const resto = lista.length - visiveis.length
  const mais = resto > 0
    ? <div className="linha"><button className="botao botao-sec" onClick={() => setN((x) => x + passo)}>Mostrar mais {Math.min(passo, resto)}</button><span className="pequeno secundario">A mostrar {visiveis.length} de {plural(lista.length, 'registo', 'registos')}</span></div>
    : lista.length > passo ? <p className="pequeno secundario">{plural(lista.length, 'registo', 'registos')}, todos à vista.</p> : null
  return { visiveis, mais }
}
