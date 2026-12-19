/** Sino do agricultor: mostra quantos avisos estão por ler e abre a página de notificações. Actualiza-se de 30 em 30 s. */
import { NavLink } from 'react-router'
import { agricultor } from '../api/servicos'
import { Icone } from '../componentes/Icone'
import { usePedido, usePolling } from '../hooks/usePedido'

export function SinoAgricultor() {
  const avisos = usePedido((s) => agricultor.notificacoes({ signal: s }), [])
  usePolling(async () => avisos.recarregar(), 30_000)
  const porLer = (avisos.dados ?? []).filter((n) => !n.lida).length
  return <NavLink to="/agricultor/notificacoes" className="sino-botao" aria-label={porLer ? `Notificações: ${porLer} por ler` : 'Notificações'}>
    <Icone nome="sino" tamanho={20} />{porLer > 0 && <span className="sino-contagem" aria-hidden="true">{porLer > 99 ? '99+' : porLer}</span>}
  </NavLink>
}
