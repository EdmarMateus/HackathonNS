/** Todas as notificações do agricultor, com busca e filtros. Abre-se pelo sino do topo. */
import { useState } from 'react'
import { agricultor } from '../../api/servicos'
import { Conteudo, Vazio } from '../../componentes/Estados'
import { Icone, type NomeIcone } from '../../componentes/Icone'
import type { NotificacaoResponse, TipoNotificacao } from '../../api/openapi-tipos'
import { dadosMudaram } from '../../estado/dados'
import { usePedido, usePolling } from '../../hooks/usePedido'
import { Cabecalho, dataHora, mensagemDeErro, plural } from '../kit'
import { filtrarAvisos, type EstadoAviso, type FiltroAvisos } from './filtrarAvisos'

const SEM_FILTROS: FiltroAvisos = { texto: '', estado: 'todas', tipo: '' }
const ICONES: Record<TipoNotificacao, NomeIcone> = {
  ApoliceActiva: 'escudo', ApoliceRecusada: 'escudo', AlertaChuva: 'chuva', AlertaSeca: 'aviso',
  Indemnizacao: 'moeda', SemIndemnizacao: 'moeda', Caso: 'mensagem', Visita: 'calendario',
}

export function Notificacoes() {
  const pedido = usePedido((s) => agricultor.notificacoes({ signal: s }), [])
  usePolling(async () => pedido.recarregar(), 30_000)
  return <div className="pilha-g avisos-pagina"><section className="bloco avisos-bloco">
    <Conteudo pedido={pedido} vazio={(l) => (l.length === 0 ? <Vazio titulo="Sem notificações">Os avisos sobre as suas apólices, o clima e as visitas aparecem aqui.</Vazio> : null)}>
      {(lista) => <Lista lista={lista} />}
    </Conteudo>
  </section></div>
}

function Lista({ lista }: { lista: NotificacaoResponse[] }) {
  const [filtro, setFiltro] = useState(SEM_FILTROS)
  const [ocupado, setOcupado] = useState('')
  const [erro, setErro] = useState('')
  const porLer = lista.filter((n) => !n.lida).length
  const estados: [EstadoAviso, string, number][] = [['todas', 'Todas', lista.length], ['por-ler', 'Por ler', porLer], ['lidas', 'Lidas', lista.length - porLer]]
  const tipos = [...new Map(lista.map((n) => [n.tipo ?? '', n.tipoNome ?? 'Aviso']))].sort((a, b) => a[1].localeCompare(b[1], 'pt'))
  const visiveis = filtrarAvisos(lista, filtro)

  async function marcarLida(id: string) {
    setErro(''); setOcupado(id)
    try { await agricultor.marcarLida(id); dadosMudaram() } catch (x) { setErro(mensagemDeErro(x)) } finally { setOcupado('') }
  }

  return <>
    <Cabecalho kicker="ACTIVIDADE DA CONTA" titulo="Todos os avisos">{porLer ? plural(porLer, 'aviso por ler', 'avisos por ler') : 'Está tudo lido.'}</Cabecalho>
    <div className="avisos-ferramentas">
      <label className="avisos-pesquisa"><Icone nome="lupa" tamanho={18} /><span className="sr-only">Pesquisar avisos</span><input type="search" value={filtro.texto} onChange={(e) => setFiltro({ ...filtro, texto: e.target.value })} placeholder="Pesquisar avisos" /></label>
      <div className="avisos-estados" role="group" aria-label="Filtrar por estado">
        {estados.map(([valor, rotulo, total]) => <button type="button" key={valor} aria-pressed={filtro.estado === valor} onClick={() => setFiltro({ ...filtro, estado: valor })}>{rotulo} <span>{total}</span></button>)}
      </div>
      <label className="avisos-tipo"><span className="sr-only">Filtrar por tipo</span><select value={filtro.tipo} onChange={(e) => setFiltro({ ...filtro, tipo: e.target.value })}><option value="">Todos os tipos</option>{tipos.map(([valor, rotulo]) => <option key={valor} value={valor}>{rotulo}</option>)}</select></label>
    </div>
    <p className="sr-only" role="status">{plural(visiveis.length, 'aviso encontrado', 'avisos encontrados')}</p>
    {erro && <p className="estado estado-erro" role="alert">{erro}</p>}
    {visiveis.length === 0
      ? <div className="avisos-sem-resultados"><Vazio titulo="Nenhum aviso encontrado">Experimente outra palavra ou outro filtro.</Vazio><button type="button" className="botao botao-sec" onClick={() => setFiltro(SEM_FILTROS)}>Limpar filtros</button></div>
      : <ol className="lista-avisos">{visiveis.map((n) => <li key={n.id} className={n.lida ? '' : 'nova'}>
        <span className={`aviso-icone aviso-${(n.tipo ?? '').toLowerCase()}`}><Icone nome={(n.tipo && ICONES[n.tipo]) || 'sino'} tamanho={19} /></span>
        <div className="aviso-corpo">
          <header><span className="aviso-categoria">{n.tipoNome ?? 'Aviso'}</span>{!n.lida && <span className="aviso-novo">Novo</span>}<time dateTime={n.criadaEm}>{dataHora(n.criadaEm)}</time></header>
          <strong className="aviso-titulo">{n.titulo ?? 'Actualização da conta'}</strong>
          <p>{n.mensagem ?? n.preVisualizacao}</p>
          {!n.lida && <button type="button" className="botao-texto" disabled={ocupado === n.id} onClick={() => void marcarLida(n.id!)}><Icone nome="certo" tamanho={16} /> Marcar como lido</button>}
        </div>
      </li>)}</ol>}
  </>
}
