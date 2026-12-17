import { Fragment, useEffect, useRef } from 'react'
import { Navigate, NavLink, Outlet, useLocation, useNavigate } from 'react-router'
import { Icone, type NomeIcone } from '../componentes/Icone'
import { Carregando } from '../componentes/Estados'
import { ROTULO_PAPEL, terminarSessao, useSessao, type Perfil } from '../estado/sessao'
import { DEMO_ACTIVA } from '../ecras/demo/flag'

type Item = { para: string; rotulo: string; icone: NomeIcone; codigo: string; fim?: boolean; secao: string; so?: 'Gestor' }

const ITENS: Record<Perfil, Item[]> = {
  agricultor: [
    { para: '/agricultor', rotulo: 'Início', icone: 'casa', codigo: 'A01', fim: true, secao: 'Principal' },
    { para: '/agricultor/fazendas', rotulo: 'Fazendas e parcelas', icone: 'mapa', codigo: 'A02', secao: 'Fazenda' },
    { para: '/agricultor/localizacao', rotulo: 'Zona e localização', icone: 'localizacao', codigo: 'A03', secao: 'Fazenda' },
    { para: '/agricultor/clima', rotulo: 'Chuva', icone: 'chuva', codigo: 'A04', secao: 'Clima' },
    { para: '/agricultor/simular', rotulo: 'Simular seguro', icone: 'mais', codigo: 'A05', secao: 'Seguro' },
    { para: '/agricultor/propostas', rotulo: 'Propostas e contratação', icone: 'documento', codigo: 'A06', secao: 'Seguro' },
    { para: '/agricultor/pagamento', rotulo: 'Pagamento do prémio', icone: 'carteira', codigo: 'A07', secao: 'Seguro' },
    { para: '/agricultor/apolices', rotulo: 'Apólices', icone: 'escudo', codigo: 'A08', secao: 'Seguro' },
    { para: '/agricultor/indemnizacoes', rotulo: 'Eventos e pagamentos', icone: 'moeda', codigo: 'A09', secao: 'Seguro' },
    { para: '/agricultor/problema', rotulo: 'Reportar problema', icone: 'mensagem', codigo: 'A10', secao: 'Apoio' },
    { para: '/agricultor/pedidos', rotulo: 'Pedidos e visitas', icone: 'lista', codigo: 'A11', secao: 'Apoio' },
    { para: '/agricultor/avisos', rotulo: 'Avisos e conta', icone: 'sino', codigo: 'A12', secao: 'Conta' },
  ],
  nossa: [
    { para: '/nossa', rotulo: 'Visão geral', icone: 'grafico', codigo: 'N01', fim: true, secao: 'Carteira' },
    { para: '/nossa/agricultores', rotulo: 'Agricultores', icone: 'pessoa', codigo: 'N02', secao: 'Carteira' },
    { para: '/nossa/provincias', rotulo: 'Distribuição', icone: 'mapa', codigo: 'N03', secao: 'Carteira' },
    { para: '/nossa/produtos', rotulo: 'Produtos', icone: 'planta', codigo: 'N04', secao: 'Produto' },
    { para: '/nossa/parametros', rotulo: 'Regras e aprovações', icone: 'parametros', codigo: 'N05', secao: 'Produto' },
    { para: '/nossa/apolices', rotulo: 'Propostas e apólices', icone: 'documento', codigo: 'N06', secao: 'Produto' },
    { para: '/nossa/cobrancas', rotulo: 'Cobranças', icone: 'carteira', codigo: 'N07', secao: 'Financeiro' },
    { para: '/nossa/pagamentos', rotulo: 'Pagamentos', icone: 'moeda', codigo: 'N11', secao: 'Financeiro' },
    { para: '/nossa/clima', rotulo: 'Dados climáticos', icone: 'servidor', codigo: 'N08', secao: 'Clima' },
    { para: '/nossa/eventos', rotulo: 'Eventos', icone: 'chuva', codigo: 'N09', secao: 'Clima' },
    { para: '/nossa/casos', rotulo: 'Casos e triagem', icone: 'mensagem', codigo: 'N10', secao: 'Operação' },
    { para: '/nossa/missoes', rotulo: 'Missões', icone: 'localizacao', codigo: 'N13', secao: 'Operação' },
    { para: '/nossa/relatorios', rotulo: 'Relatórios e equipa', icone: 'lista', codigo: 'N14', secao: 'Operação' },
    ...(DEMO_ACTIVA ? [{ para: '/nossa/demo', rotulo: 'Demonstração', icone: 'consola', codigo: 'D01', secao: 'Demonstração', so: 'Gestor' } as Item] : []),
  ],
  inspector: [
    { para: '/inspector', rotulo: 'O meu trabalho', icone: 'casa', codigo: 'I01', fim: true, secao: 'Principal' },
    { para: '/inspector/sincronizacao', rotulo: 'Sincronização', icone: 'servidor', codigo: 'I08', secao: 'Principal' },
  ],
}

const AREA: Record<Perfil, [string, NomeIcone]> = { agricultor: ['Agricultor', 'escudo'], nossa: ['Funcionário NOSSA', 'edificio'], inspector: ['Inspector', 'lista'] }

function Navegacao({ itens, rotulo }: { itens: Item[]; rotulo: string }) {
  return (
    <nav aria-label={rotulo} className="nav-lateral">
      <ul>{itens.map((i, n) => <Fragment key={i.para}>
        {(n === 0 || itens[n - 1].secao !== i.secao) && <li className="nav-grupo-titulo" aria-hidden="true">{i.secao}</li>}
        <li><NavLink to={i.para} end={i.fim}><Icone nome={i.icone} /><span>{i.rotulo}</span></NavLink></li>
      </Fragment>)}</ul>
    </nav>
  )
}

/** Código e título do ecrã actual, pelo item de navegação que melhor corresponde à rota. */
function useEcraActual(itens: Item[]) {
  const { pathname } = useLocation()
  const item = [...itens].sort((a, b) => b.para.length - a.para.length).find((i) => (i.fim ? pathname === i.para : pathname === i.para || pathname.startsWith(`${i.para}/`)))
  if (pathname.startsWith('/inspector/missoes/')) return { codigo: 'I02', rotulo: 'Missão' }
  return item ? { codigo: item.codigo, rotulo: item.rotulo } : { codigo: '', rotulo: '' }
}

function useFocoNoConteudo() {
  const { pathname } = useLocation()
  const ref = useRef<HTMLElement>(null)
  useEffect(() => { ref.current?.focus({ preventScroll: false }) }, [pathname])
  return ref
}

function iniciais(nome: string) {
  return nome.trim().split(/\s+/).filter(Boolean).slice(0, 2).map((p) => p[0]).join('').toUpperCase() || '—'
}

export function BotaoSair() {
  const navegar = useNavigate()
  return <button className="botao-texto botao-sair" onClick={() => { void terminarSessao().then(() => navegar('/', { replace: true })) }}><Icone nome="sair" tamanho={18} /> Terminar sessão</button>
}

/** Guarda de rota: sem sessão → entrada; sessão de outra área → a sua área inicial. */
export function Layout({ perfil }: { perfil: Perfil }) {
  const s = useSessao()
  const ref = useFocoNoConteudo()
  const itens = ITENS[perfil].filter((i) => !i.so || s.papel === i.so)
  const ecra = useEcraActual(itens)
  if (s.estado === 'a-verificar') return <main id="conteudo" className="principal pilha"><Carregando texto="A retomar a sessão…" /></main>
  if (s.estado !== 'autenticado') return <Navigate to="/" replace />
  if (s.perfil !== perfil) return <Navigate to={s.perfil ? `/${s.perfil}` : '/'} replace />
  const [area, icone] = AREA[perfil]
  return (
    <div className={`shell ${perfil === 'agricultor' ? 'shell-agricultor' : `shell-trabalho shell-trabalho-${perfil}`}`}>
      <header className="topo">
        <div className="dashboard-top-title">{ecra.codigo && <span className="dashboard-top-code">{ecra.codigo}</span>}<div><h1>{ecra.rotulo || area}</h1><p>{area}{s.papel && perfil === 'nossa' ? ` · ${ROTULO_PAPEL[s.papel]}` : ''}</p></div></div>
        <div className="topo-accoes"><span className="header-avatar" title={s.nome} aria-label={`Sessão de ${s.nome}`}>{iniciais(s.nome)}</span></div>
      </header>
      <aside className="lateral">
        <div className="lateral-marca"><span className="marca-simbolo"><Icone nome="escudo" tamanho={26} /></span><span><strong>AgroProtecção</strong><small>PARAMÉTRICA ANGOLA</small></span></div>
        <div className="area-perfil"><Icone nome={icone} tamanho={24} /><span><small>{s.nome}</small><strong>{s.papel ? ROTULO_PAPEL[s.papel] : area}</strong></span></div>
        <Navegacao itens={itens} rotulo={`Menu de ${area}`} />
        <div className="lateral-rodape"><BotaoSair /></div>
      </aside>
      <main id="conteudo" ref={ref} tabIndex={-1} className="principal"><Outlet /></main>
      <nav aria-label="Menu principal" className="nav-baixo"><ul>{itens.slice(0, 5).map((i) => <li key={i.para}><NavLink to={i.para} end={i.fim}><Icone nome={i.icone} /><span>{i.rotulo}</span></NavLink></li>)}</ul></nav>
    </div>
  )
}
