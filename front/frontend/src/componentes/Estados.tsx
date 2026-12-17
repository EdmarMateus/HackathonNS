import type { ReactNode } from 'react'
import { Icone } from './Icone'

export function Carregando({ texto = 'A carregar…' }: { texto?: string }) {
  return <div className="estado estado-carregar" role="status" aria-live="polite"><span className="roda" aria-hidden="true" />{texto}</div>
}

export function Vazio({ titulo, children, accao }: { titulo: string; children?: ReactNode; accao?: ReactNode }) {
  return <div className="estado estado-vazio"><h3>{titulo}</h3>{children && <p>{children}</p>}{accao}</div>
}

/** Erro em três partes: o que aconteceu, o que ficou guardado, como continuar. */
export function Erro({ mensagem, guardado = 'Nada foi alterado.', onRepetir }: { mensagem: string; guardado?: string; onRepetir?: () => void }) {
  return (
    <div className="estado estado-erro" role="alert">
      <h3><Icone nome="aviso" /> {mensagem}</h3>
      <p>{guardado}</p>
      {onRepetir && <div className="linha"><button className="botao" onClick={onRepetir}>Tentar de novo</button></div>}
    </div>
  )
}

/** Parte do ecrã sem endpoint no servidor: estado vazio honesto, sem dados inventados. */
export function SemEndpoint({ titulo, children }: { titulo: string; children?: ReactNode }) {
  return (
    <div className="estado estado-vazio">
      <h3><Icone nome="servidor" /> {titulo}</h3>
      <p>{children ?? 'O servidor ainda não publica esta informação. Quando existir, aparece aqui.'}</p>
    </div>
  )
}

/** Envolve um pedido: carregar → erro → vazio → conteúdo. */
export function Conteudo<T>({ pedido, vazio, children }: { pedido: { dados: T | undefined; erro: string; aCarregar: boolean; recarregar: () => void }; vazio?: (d: T) => ReactNode | null; children: (d: T) => ReactNode }) {
  if (pedido.erro && pedido.dados === undefined) return <Erro mensagem={pedido.erro} onRepetir={pedido.recarregar} />
  if (pedido.dados === undefined) return <Carregando />
  const v = vazio?.(pedido.dados)
  return <>{pedido.erro && <Erro mensagem={pedido.erro} guardado="Mostramos os últimos dados carregados." onRepetir={pedido.recarregar} />}{v ?? children(pedido.dados)}</>
}
