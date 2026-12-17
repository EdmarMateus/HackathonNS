import { Link, NavLink, Navigate, Outlet, useLocation } from 'react-router'
import { Fragment, useEffect, useRef } from 'react'
import { BotaoSair, ConsolaDemo } from '../componentes/Global'
import { Icone, type NomeIcone } from '../componentes/Icone'
import { BadgeApolice } from '../componentes/EstadoBadge'
import { useSessao, type Perfil } from '../estado/sessao'
import { dataHora } from '../dominio/formato'
import { ProvedorAgricultor, useAgricultor } from './agricultor/contexto'
import { usePedido } from '../hooks/usePedido'
import type { Missao } from '../api/tipos'
import { carregarMissoesInspector } from './inspector/dados'

type Item = { para: string; rotulo: string; icone: NomeIcone; fim?: boolean; secao?: string }

function Navegacao({ itens, rotulo, classe }: { itens: Item[]; rotulo: string; classe: string }) {
  return (
    <nav aria-label={rotulo} className={classe}>
      <ul>{itens.map((i, index) => <Fragment key={i.para}>
        {i.secao && (index === 0 || itens[index - 1]?.secao !== i.secao) && <li className="nav-grupo-titulo" aria-hidden="true">{i.secao}</li>}
        <li><NavLink to={i.para} end={i.fim}><Icone nome={i.icone} /><span>{i.rotulo}</span></NavLink></li>
      </Fragment>)}</ul>
    </nav>
  )
}

/** Move o foco para o conteúdo principal quando muda de ecrã. */
function useFocoNoConteudo() {
  const { pathname } = useLocation()
  const ref = useRef<HTMLElement>(null)
  useEffect(() => {
    ref.current?.focus({ preventScroll: false })
  }, [pathname])
  return ref
}

function Guarda({ perfil, children }: { perfil: Perfil; children: React.ReactNode }) {
  const s = useSessao()
  if (s.perfil !== perfil) return <Navigate to="/" replace />
  if (perfil === 'agricultor' && !s.agricultorId) return <Navigate to="/" replace />
  return <>{children}</>
}

const ITENS_AGRICULTOR: Item[] = [
  { para: '/agricultor', rotulo: 'Início', icone: 'casa', fim: true, secao: 'Principal' },
  { para: '/agricultor/apolices', rotulo: 'Seguro', icone: 'escudo', secao: 'Seguro' },
  { para: '/agricultor/clima', rotulo: 'Chuva', icone: 'chuva', secao: 'Clima' },
  { para: '/agricultor/indemnizacoes', rotulo: 'Indemnizações', icone: 'moeda', secao: 'Seguro' },
  { para: '/agricultor/ajuda', rotulo: 'Ajuda', icone: 'ajuda', secao: 'Apoio' },
]
const ITENS_AGRICULTOR_LATERAL: Item[] = [
  { para: '/agricultor', rotulo: 'Início', icone: 'casa', fim: true, secao: 'Principal' },
  { para: '/agricultor/fazendas', rotulo: 'Fazendas e parcelas', icone: 'planta', secao: 'Fazenda' },
  { para: '/agricultor/localizacao', rotulo: 'Zona e localização', icone: 'localizacao', secao: 'Fazenda' },
  { para: '/agricultor/clima', rotulo: 'Clima', icone: 'chuva', secao: 'Clima' },
  { para: '/agricultor/simular', rotulo: 'Simular seguro', icone: 'grafico', secao: 'Seguro' },
  { para: '/agricultor/contratar', rotulo: 'Revisão e contratação', icone: 'documento', secao: 'Seguro' },
  { para: '/agricultor/pagamento', rotulo: 'Pagamento do prémio', icone: 'carteira', secao: 'Seguro' },
  { para: '/agricultor/apolices', rotulo: 'Apólices', icone: 'escudo', secao: 'Seguro' },
  { para: '/agricultor/indemnizacoes', rotulo: 'Eventos e indemnizações', icone: 'moeda', secao: 'Seguro' },
  { para: '/agricultor/problema', rotulo: 'Reportar problema', icone: 'mensagem', secao: 'Apoio' },
  { para: '/agricultor/pedidos', rotulo: 'Pedidos e visitas', icone: 'lista', secao: 'Apoio' },
  { para: '/agricultor/ajuda', rotulo: 'Ajuda e conta', icone: 'ajuda', secao: 'Conta' },
]

/** Contexto permanente: fazenda, campanha e número da apólice. */
function ContextoAgricultor({ compacto }: { compacto?: boolean }) {
  const { pedido, apoliceActual, fazendaDe } = useAgricultor()
  const d = pedido.dados
  const fazenda = apoliceActual ? fazendaDe(apoliceActual.parcelaId) : d?.fazendas[0]
  return (
    <dl className={`contexto${compacto ? ' compacto' : ''}`} aria-label="Contexto">
      <div><dt>Agricultor</dt><dd>{d?.agricultor.nome ?? '…'}</dd></div>
      <div><dt>Fazenda</dt><dd>{fazenda ? `${fazenda.nome} · ${fazenda.localizacao.provinciaNome}` : 'Sem fazenda registada'}</dd></div>
      <div><dt>Campanha</dt><dd>2026/27</dd></div>
      <div><dt>Apólice</dt><dd>{apoliceActual ? <>{apoliceActual.numero} <BadgeApolice estado={apoliceActual.estado} /></> : 'Ainda sem seguro'}</dd></div>
    </dl>
  )
}

function Sino() {
  const { naoLidas } = useAgricultor()
  return (
    <NavLink to="/agricultor/avisos" className="sino" aria-label={naoLidas ? `Avisos: ${naoLidas} por ler` : 'Avisos'}>
      <Icone nome="sino" tamanho={22} />{naoLidas > 0 && <span className="contador" aria-hidden="true">{naoLidas}</span>}
    </NavLink>
  )
}

function iniciais(nome: string) {
  const partes = nome.replace('[DEMO] ', '').trim().split(/\s+/).filter(Boolean)
  return partes.slice(0, 2).map((p) => p[0]).join('').toUpperCase() || 'MA'
}

function CabecalhoDashboard({ perfil, nome, agricultor }: { perfil: 'agricultor' | 'nossa' | 'inspector'; nome: string; agricultor?: boolean }) {
  const local = useLocation()
  const dashboard = perfil === 'agricultor' ? local.pathname === '/agricultor' : perfil === 'nossa' ? local.pathname === '/nossa' : local.pathname === '/inspector'
  const etapaInspector = new URLSearchParams(local.search).get('etapa') ?? 'detalhe'
  const codigoEtapaInspector: Record<string, string> = { detalhe: 'I02', preparacao: 'I03', visita: 'I04', evidencias: 'I05', relatorio: 'I06', complementos: 'I07', sincronizacao: 'I08' }
  const codigo = perfil === 'agricultor' ? (local.pathname.startsWith('/agricultor/indemnizacoes') ? 'A09' : local.pathname === '/agricultor/pagamento' || local.pathname.startsWith('/agricultor/pagar') ? 'A07' : local.pathname.startsWith('/agricultor/apolices') ? 'A08' : local.pathname === '/agricultor/localizacao' ? 'A03' : local.pathname.startsWith('/agricultor/fazendas') ? 'A02' : local.pathname.startsWith('/agricultor/clima') ? 'A04' : local.pathname.startsWith('/agricultor/simular') ? 'A05' : local.pathname.startsWith('/agricultor/contratar') ? 'A06' : 'A01') : perfil === 'nossa' ? local.pathname === '/nossa/clima' ? 'N08' : 'N01' : dashboard ? 'I01' : codigoEtapaInspector[etapaInspector] ?? 'I02'
  const paginasNossa: Record<string, [string, string]> = {
    '/nossa': ['Visão geral', 'Desempenho e prioridades'], '/nossa/agricultores': ['Agricultores', 'Carteira de agricultores'], '/nossa/provincias': ['Distribuição', 'Concentração territorial'],
    '/nossa/produtos': ['Produtos', 'Modelos, regras e versões'], '/nossa/parametros': ['Regras e aprovações', 'Parâmetros de produto e aprovação'], '/nossa/apolices': ['Propostas e apólices', 'Subscrição, estados e emissões'],
    '/nossa/cobrancas': ['Cobranças', 'Prémios emitidos e recebidos'], '/nossa/pagamentos': ['Pagamentos', 'Indemnizações e transferências'], '/nossa/indemnizacoes': ['Pagamentos', 'Indemnizações e transferências'], '/nossa/clima': ['Dados climáticos', 'Fontes e qualidade'],
    '/nossa/eventos': ['Eventos', 'Eventos e decisões paramétricas'], '/nossa/casos': ['Casos e triagem', 'Pedidos que precisam de acompanhamento'], '/nossa/missoes': ['Missões', 'Agentes e inspecções'],
    '/nossa/relatorios': ['Relatórios e decisões', 'Indicadores e decisões da carteira'], '/nossa/auditoria': ['Equipa e auditoria', 'Permissões e histórico de actividade'],
  }
  const paginaNossa = paginasNossa[local.pathname] ?? Object.entries(paginasNossa).find(([caminho]) => caminho !== '/nossa' && local.pathname.startsWith(`${caminho}/`))?.[1] ?? paginasNossa['/nossa']
  const titulosInspector: Record<string, string> = { detalhe: 'Detalhe da missão', preparacao: 'Preparação da visita', visita: 'Visita de campo', evidencias: 'Evidências', relatorio: 'Relatório', complementos: 'Complementos', sincronizacao: 'Sincronização' }
  const subtitulosInspector: Record<string, string> = { detalhe: 'Missão e informação de campo', preparacao: 'Agenda, equipa e material', visita: 'Chegada e condições', evidencias: 'Fotografias e observações', relatorio: 'Conclusão técnica', complementos: 'Correcções e versões', sincronizacao: 'Dados locais e envios' }
  const titulo = perfil === 'agricultor'
    ? (local.pathname === '/agricultor' ? 'Início' : local.pathname === '/agricultor/localizacao' ? 'Zona e localização' : local.pathname.startsWith('/agricultor/indemnizacoes') ? 'Eventos e indemnizações' : local.pathname === '/agricultor/pagamento' || local.pathname.startsWith('/agricultor/pagar') ? 'Pagamento do prémio' : local.pathname.startsWith('/agricultor/fazendas') ? 'Fazendas e parcelas' : local.pathname.startsWith('/agricultor/simular') ? 'Simular seguro' : local.pathname.startsWith('/agricultor/contratar') ? 'Revisão e contratação' : local.pathname.startsWith('/agricultor/apolices') ? 'Apólices' : local.pathname.startsWith('/agricultor/clima') ? 'Clima' : local.pathname.startsWith('/agricultor/avisos') ? 'Avisos' : local.pathname.startsWith('/agricultor/pedidos') ? 'Pedidos e visitas' : local.pathname.startsWith('/agricultor/problema') ? 'Reportar problema' : local.pathname.startsWith('/agricultor/ajuda') ? 'Ajuda e conta' : 'Área do agricultor')
    : perfil === 'nossa' ? paginaNossa[0] : dashboard ? 'O meu trabalho' : titulosInspector[etapaInspector] ?? 'Detalhe da missão'
  const subtitulo = perfil === 'agricultor'
    ? (local.pathname === '/agricultor' ? 'A sua proteção num olhar' : local.pathname === '/agricultor/localizacao' ? 'Mapa e zona das suas fazendas' : local.pathname.startsWith('/agricultor/indemnizacoes') ? 'Cálculos e pagamentos' : local.pathname === '/agricultor/pagamento' || local.pathname.startsWith('/agricultor/pagar') ? 'Pagamento simulado' : local.pathname.startsWith('/agricultor/fazendas') ? 'Culturas, áreas e cadastro' : local.pathname.startsWith('/agricultor/clima') ? 'Chuva observada e previsão' : 'AgroProtecção · protótipo demonstrativo')
    : perfil === 'nossa' ? paginaNossa[1] : dashboard ? 'Tarefas e prioridades' : subtitulosInspector[etapaInspector] ?? subtitulosInspector.detalhe
  return <header className="topo">
    <div className="dashboard-top-title"><span className="dashboard-top-code">{codigo}</span><div><h1>{titulo}</h1><p>{subtitulo}</p></div></div>
    <div className="topo-accoes">
      {perfil === 'inspector' && <span className="header-online"><span /> Online</span>}
      {agricultor ? <Sino /> : <span className="sino" aria-hidden="true"><Icone nome="sino" tamanho={21} /></span>}
      <span className="header-avatar" aria-label={`Perfil de ${nome}`}>{iniciais(nome)}</span>
    </div>
  </header>
}

function UltimoAviso() {
  const { ultimaNotificacao: n } = useAgricultor()
  if (!n) return <p className="secundario pequeno">Sem avisos novos.</p>
  return <div className="ultimo-aviso"><p className="pequeno secundario">{dataHora(n.criadaEm)}</p><p><strong>{n.titulo}</strong></p><p className="pequeno">{n.mensagem}</p></div>
}

export function LayoutAgricultor() {
  const ref = useFocoNoConteudo()
  const sessao = useSessao()
  return (
    <Guarda perfil="agricultor">
      <ProvedorAgricultor>
        <div className="shell shell-agricultor">
          <CabecalhoDashboard perfil="agricultor" nome={sessao.nome} agricultor />
          <div className="contexto-movel"><ContextoAgricultor compacto /></div>
          <aside className="lateral">
            <div className="lateral-marca"><span className="marca-simbolo"><Icone nome="folha" tamanho={26} /></span><span><strong>AgroProtecção</strong><small>PARAMÉTRICA ANGOLA</small></span></div>
            <div className="area-perfil"><Icone nome="planta" tamanho={24} /><span><small>Área de</small><strong>Agricultor</strong></span></div>
            <Navegacao itens={ITENS_AGRICULTOR_LATERAL} rotulo="Menu do agricultor" classe="nav-lateral" />
            <div className="lateral-rodape"><BotaoSair /><ConsolaDemo /></div>
          </aside>
          <main id="conteudo" ref={ref} tabIndex={-1} className="principal"><Outlet /></main>
          <aside className="painel-contexto" aria-label="O seu contexto">
            <h2 className="h-painel">A sua lavra</h2>
            <ContextoAgricultor />
            <h2 className="h-painel">Último aviso</h2>
            <UltimoAviso />
          </aside>
          <Navegacao itens={ITENS_AGRICULTOR} rotulo="Menu principal" classe="nav-baixo" />
          <div className="consola-movel"><ConsolaDemo /></div>
        </div>
      </ProvedorAgricultor>
    </Guarda>
  )
}

const ITENS_NOSSA: Item[] = [
  { para: '/nossa', rotulo: 'Visão geral', icone: 'grafico', fim: true, secao: 'Carteira' },
  { para: '/nossa/agricultores', rotulo: 'Agricultores', icone: 'pessoa', secao: 'Carteira' },
  { para: '/nossa/provincias', rotulo: 'Distribuição', icone: 'mapa', secao: 'Carteira' },
  { para: '/nossa/produtos', rotulo: 'Produtos', icone: 'planta', secao: 'Produto' },
  { para: '/nossa/parametros', rotulo: 'Regras e aprovações', icone: 'parametros', secao: 'Produto' },
  { para: '/nossa/apolices', rotulo: 'Propostas e apólices', icone: 'documento', secao: 'Produto' },
  { para: '/nossa/cobrancas', rotulo: 'Cobranças', icone: 'carteira', secao: 'Financeiro' },
  { para: '/nossa/pagamentos', rotulo: 'Pagamentos', icone: 'moeda', secao: 'Financeiro' },
  { para: '/nossa/clima', rotulo: 'Dados climáticos', icone: 'servidor', secao: 'Clima' },
  { para: '/nossa/eventos', rotulo: 'Eventos', icone: 'chuva', secao: 'Clima' },
  { para: '/nossa/casos', rotulo: 'Casos e triagem', icone: 'mensagem', secao: 'Operação' },
  { para: '/nossa/missoes', rotulo: 'Missões', icone: 'localizacao', secao: 'Operação' },
  { para: '/nossa/relatorios', rotulo: 'Relatórios e decisões', icone: 'documento', secao: 'Operação' },
  { para: '/nossa/auditoria', rotulo: 'Equipa e auditoria', icone: 'lista', secao: 'Operação' },
]

function NavegacaoInspector() {
  const local = useLocation()
  const tarefas = usePedido<Missao[]>(carregarMissoesInspector, [])
  const idRota = local.pathname.match(/^\/inspector\/missoes\/([^/]+)/)?.[1]
  const missaoSeleccionada = tarefas.dados?.find((m) => m.estado !== 'RelatorioEnviado') ?? tarefas.dados?.[0]
  const id = idRota ?? missaoSeleccionada?.id
  const etapa = new URLSearchParams(local.search).get('etapa') ?? 'detalhe'
  const passos = [
    ['detalhe', 'Detalhe da missão', 'lista'], ['preparacao', 'Preparação da visita', 'prancheta'],
    ['visita', 'Visita de campo', 'localizacao'], ['evidencias', 'Evidências', 'documento'],
    ['relatorio', 'Relatório', 'prancheta'], ['complementos', 'Complementos', 'mais'], ['sincronizacao', 'Sincronização', 'servidor'],
  ] as const
  return <nav aria-label="Menu do inspector" className="nav-lateral nav-inspector"><ul>
    <li className="nav-grupo-titulo">Principal</li><li><NavLink to="/inspector" end><Icone nome="casa" /><span>O meu trabalho</span></NavLink></li>
    <li className="nav-grupo-titulo">Missão em campo</li>
    {passos.map(([key, rotulo, icone]) => {
      const activo = !!idRota && idRota === id && etapa === key
      return <li key={key}>{id ? <Link to={`/inspector/missoes/${id}?etapa=${key}`} className={activo ? 'active' : ''} aria-current={activo ? 'page' : undefined}><Icone nome={icone} /><span>{rotulo}</span></Link> : <span className="nav-inspector-desactivado" aria-disabled="true" title={tarefas.aCarregar ? 'A carregar as missões atribuídas' : 'Não há uma missão disponível'}><Icone nome={icone} /><span>{rotulo}</span></span>}</li>
    })}
  </ul></nav>
}

export function LayoutTrabalho({ perfil }: { perfil: 'nossa' | 'inspector' }) {
  const ref = useFocoNoConteudo()
  const s = useSessao()
  const itens = perfil === 'nossa' ? ITENS_NOSSA : [{ para: '/inspector', rotulo: 'O meu trabalho', icone: 'lista' as const, fim: true, secao: 'Principal' }]
  return (
    <Guarda perfil={perfil}>
      <div className={`shell shell-trabalho shell-trabalho-${perfil}`}>
        <CabecalhoDashboard perfil={perfil} nome={s.nome} />
        <aside className="lateral">
          <div className="lateral-marca"><span className="marca-simbolo"><Icone nome="folha" tamanho={26} /></span><span><strong>AgroProtecção</strong><small>PARAMÉTRICA ANGOLA</small></span></div>
          <div className="area-perfil"><Icone nome={perfil === 'nossa' ? 'edificio' : 'lista'} tamanho={24} /><span><small>Área de</small><strong>{perfil === 'nossa' ? 'Funcionário NOSSA' : 'Inspector'}</strong></span></div>
          {perfil === 'nossa' ? <Navegacao itens={itens} rotulo="Menu NOSSA" classe="nav-lateral" /> : <NavegacaoInspector />}
          <div className="lateral-rodape"><BotaoSair /><ConsolaDemo /></div>
        </aside>
        <main id="conteudo" ref={ref} tabIndex={-1} className="principal"><Outlet /></main>
      </div>
    </Guarda>
  )
}
