/** Substitui o ecrã de erro do router: recupera sozinho de uma versão antiga e, no resto, explica e deixa continuar. */
import { useEffect, useState } from 'react'
import { useRouteError } from 'react-router'
import { falhouFicheiro, podeRecarregar } from '../dominio/versaoAntiga'
import { Carregando, Erro } from './Estados'

function armazem() { try { return window.sessionStorage } catch { return null } }

export function ErroDaPagina() {
  const erro = useRouteError()
  const [aRecarregar, setARecarregar] = useState(() => navigator.onLine && falhouFicheiro(erro))
  useEffect(() => {
    // Sem rede não se recarrega: perdia-se a aplicação que ainda está aberta.
    if (navigator.onLine && podeRecarregar(erro, armazem())) window.location.reload()
    else setARecarregar(false)
  }, [erro])
  if (aRecarregar) return <div className="principal"><Carregando texto="A abrir a versão mais recente…" /></div>
  const mensagem = !falhouFicheiro(erro) ? 'Esta página teve um problema.' : navigator.onLine ? 'Não foi possível abrir esta página.' : 'Sem ligação à internet.'
  return <div className="principal pilha">
    <Erro mensagem={mensagem} guardado={navigator.onLine ? 'Tente de novo. Se continuar, volte ao início ou contacte a NOSSA.' : 'Verifique a ligação e tente de novo.'} onRepetir={() => window.location.reload()} />
    <p><a href="/">Voltar à página inicial</a></p>
  </div>
}
