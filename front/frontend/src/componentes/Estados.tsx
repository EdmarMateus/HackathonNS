import type { ReactNode } from 'react'
import { Icone } from './Icone'
import { definirContingencia, useModo } from '../estado/modo'

export function Carregando({ texto = 'A carregar…' }: { texto?: string }) {
  return <div className="estado estado-carregar" role="status" aria-live="polite"><span className="roda" aria-hidden="true" />{texto}</div>
}

export function Vazio({ titulo, children, accao }: { titulo: string; children?: ReactNode; accao?: ReactNode }) {
  return <div className="estado estado-vazio"><h3>{titulo}</h3>{children && <p>{children}</p>}{accao}</div>
}

/** Erro em três partes: o que aconteceu, o que ficou guardado, como continuar. */
export function Erro({ mensagem, guardado = 'Nada foi alterado.', onRepetir }: { mensagem: string; guardado?: string; onRepetir?: () => void }) {
  const { contingencia } = useModo()
  return (
    <div className="estado estado-erro" role="alert">
      <h3><Icone nome="aviso" /> {mensagem}</h3>
      <p>{guardado}</p>
      <div className="linha">
        {onRepetir && <button className="botao" onClick={onRepetir}>Tentar de novo</button>}
        {!contingencia && <button className="botao botao-sec" onClick={() => definirContingencia(true)}>Usar dados de exemplo</button>}
      </div>
    </div>
  )
}

/** Função que o servidor ainda não publicou: explicar, em vez de mostrar uma lista vazia. */
export function NaoDisponivel({ funcao }: { funcao: string }) {
  return (
    <div className="estado estado-vazio">
      <h3><Icone nome="servidor" /> {funcao} ainda não existe no servidor</h3>
      <p>Esta parte está pronta no ecrã e funciona com os dados de exemplo. Ligue o modo contingência para a demonstrar.</p>
      <button className="botao botao-sec" onClick={() => definirContingencia(true)}>Ligar modo contingência</button>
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
