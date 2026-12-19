/** Sino de quem trabalha na NOSSA: avisos partilhados da equipa ou, na área do Inspector, só os seus. Actualiza-se de 30 em 30 s. */
import { useEffect, useRef, useState } from 'react'
import { useNavigate } from 'react-router'
import { campo, staff } from '../api/servicos'
import type { NotificacaoEquipaResponse } from '../api/openapi-tipos'
import { Icone } from '../componentes/Icone'
import { usePedido, usePolling } from '../hooks/usePedido'
import { dataHora } from '../ecras/kit'

export function AvisosEquipa({ perfil }: { perfil: 'nossa' | 'inspector' }) {
  const inspector = perfil === 'inspector'
  const avisos = usePedido((s) => (inspector ? campo.notificacoes({ signal: s }) : staff.notificacoesEquipa({ signal: s })), [inspector])
  const [aberto, setAberto] = useState(false)
  const ref = useRef<HTMLDivElement>(null)
  const navegar = useNavigate()
  usePolling(async () => avisos.recarregar(), 30_000)
  useEffect(() => {
    if (!aberto) return
    const fora = (e: PointerEvent) => { if (!ref.current?.contains(e.target as Node)) setAberto(false) }
    const esc = (e: KeyboardEvent) => { if (e.key === 'Escape') setAberto(false) }
    document.addEventListener('pointerdown', fora); document.addEventListener('keydown', esc)
    return () => { document.removeEventListener('pointerdown', fora); document.removeEventListener('keydown', esc) }
  }, [aberto])
  const lista = avisos.dados ?? []
  const porLer = lista.filter((n) => !n.lida).length
  async function abrir({ id, propostaId, missaoId, titulo }: NotificacaoEquipaResponse) {
    setAberto(false)
    if (inspector) { if (missaoId) navegar(`/inspector/missoes/${missaoId}${titulo?.startsWith('Complemento') ? '/complementos' : ''}`) }
    else if (propostaId) navegar(`/nossa/apolices?proposta=${propostaId}`)
    else if (missaoId) navegar('/nossa/missoes')
    try { await (inspector ? campo.marcarAvisoLido(id!) : staff.marcarAvisoLido(id!)); avisos.recarregar() } catch { /* continua por ler; tenta-se na próxima abertura */ }
  }
  return <div className="sino-equipa" ref={ref}>
    <button type="button" className="sino-botao" aria-expanded={aberto} aria-label={porLer ? `Notificações: ${porLer} por ler` : 'Notificações'} onClick={() => setAberto(!aberto)}>
      <Icone nome="sino" tamanho={20} />{porLer > 0 && <span className="sino-contagem" aria-hidden="true">{porLer > 9 ? '9+' : porLer}</span>}
    </button>
    {aberto && <div className="sino-painel">
      <strong>Notificações</strong>
      {avisos.erro && <p className="estado estado-erro" role="alert">{avisos.erro}</p>}
      {!avisos.erro && lista.length === 0 && <p className="secundario">Sem notificações.</p>}
      <ul>{lista.map((n) => <li key={n.id}><button type="button" className={n.lida ? '' : 'por-ler'} onClick={() => void abrir(n)}><strong>{n.titulo}</strong><span>{n.mensagem}</span><small>{dataHora(n.criadaEm)}</small></button></li>)}</ul>
    </div>}
  </div>
}
