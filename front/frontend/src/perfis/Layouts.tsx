import { Fragment, useEffect, useRef, useState } from 'react'
import { Navigate, NavLink, Outlet, useLocation, useNavigate } from 'react-router'
import { Icone, type NomeIcone } from '../componentes/Icone'
import { Carregando } from '../componentes/Estados'
import { ROTULO_PAPEL, terminarSessao, useSessao, type Perfil } from '../estado/sessao'
import { DEMO_ACTIVA } from '../ecras/demo/flag'

type Item = { para: string; rotulo: string; icone: NomeIcone; codigo: string; fim?: boolean; secao: string; so?: 'Gestor'; curto?: string }

/** Atalhos do menu de baixo (ecrã estreito), por perfil; o resto fica no botão Menu. */
const ATALHOS: Record<Perfil, string[]> = {
  agricultor: ['/agricultor', '/agricultor/clima', '/agricultor/simular', '/agricultor/apolices'],
  nossa: ['/nossa', '/nossa/casos', '/nossa/pagamentos', '/nossa/missoes'],
  inspector: ['/inspector', '/inspector/sincronizacao'],
}

const ITENS: Record<Perfil, Item[]> = {
  agricultor: [
    { para: '/agricultor', rotulo: 'Início', icone: 'casa', codigo: 'A01', fim: true, secao: 'Principal' },
    { para: '/agricultor/fazendas', rotulo: 'Fazendas e parcelas', icone: 'planta', codigo: 'A02', secao: 'Fazenda' },
    { para: '/agricultor/localizacao', rotulo: 'Zona e localização', icone: 'mapa', codigo: 'A03', secao: 'Fazenda' },
    { para: '/agricultor/clima', rotulo: 'Clima', icone: 'chuva', codigo: 'A04', secao: 'Clima' },
    { para: '/agricultor/simular', rotulo: 'Simular seguro', curto: 'Simular', icone: 'grafico', codigo: 'A05', secao: 'Seguro' },
    { para: '/agricultor/propostas', rotulo: 'Propostas e contratação', icone: 'documento', codigo: 'A06', secao: 'Seguro' },
    { para: '/agricultor/pagamento', rotulo: 'Pagamento do prémio', icone: 'carteira', codigo: 'A07', secao: 'Seguro' },
    { para: '/agricultor/apolices', rotulo: 'Apólices', icone: 'escudo', codigo: 'A08', secao: 'Seguro' },
    { para: '/agricultor/indemnizacoes', rotulo: 'Eventos e pagamentos', icone: 'moeda', codigo: 'A09', secao: 'Seguro' },
    { para: '/agricultor/problema', rotulo: 'Reportar problema', icone: 'mensagem', codigo: 'A10', secao: 'Apoio' },
    { para: '/agricultor/pedidos', rotulo: 'Pedidos e visitas', icone: 'lista', codigo: 'A11', secao: 'Apoio' },
    { para: '/agricultor/avisos', rotulo: 'Avisos e conta', icone: 'sino', codigo: 'A12', secao: 'Conta' },
  ],
  nossa: [
    { para: '/nossa', rotulo: 'Visão geral', curto: 'Início', icone: 'grafico', codigo: 'N01', fim: true, secao: 'Carteira' },
    { para: '/nossa/agricultores', rotulo: 'Agricultores', icone: 'pessoa', codigo: 'N02', secao: 'Carteira' },
    { para: '/nossa/provincias', rotulo: 'Distribuição', icone: 'mapa', codigo: 'N03', secao: 'Carteira' },
    { para: '/nossa/produtos', rotulo: 'Produtos', icone: 'planta', codigo: 'N04', secao: 'Produto' },
    { para: '/nossa/parametros', rotulo: 'Regras e aprovações', icone: 'parametros', codigo: 'N05', secao: 'Produto' },
    { para: '/nossa/risco', rotulo: 'Risco e acumulação', icone: 'aviso', codigo: 'N15', secao: 'Produto' },
    { para: '/nossa/apolices', rotulo: 'Propostas e apólices', icone: 'documento', codigo: 'N06', secao: 'Produto' },
    { para: '/nossa/cobrancas', rotulo: 'Cobranças', icone: 'carteira', codigo: 'N07', secao: 'Financeiro' },
    { para: '/nossa/pagamentos', rotulo: 'Pagamentos', icone: 'moeda', codigo: 'N11', secao: 'Financeiro' },
    { para: '/nossa/clima', rotulo: 'Dados climáticos', icone: 'servidor', codigo: 'N08', secao: 'Clima' },
    { para: '/nossa/eventos', rotulo: 'Eventos', icone: 'chuva', codigo: 'N09', secao: 'Clima' },
    { para: '/nossa/casos', rotulo: 'Casos e triagem', curto: 'Casos', icone: 'mensagem', codigo: 'N10', secao: 'Operação' },
    { para: '/nossa/missoes', rotulo: 'Missões', icone: 'localizacao', codigo: 'N13', secao: 'Operação' },
    { para: '/nossa/relatorios', rotulo: 'Relatórios e equipa', icone: 'lista', codigo: 'N14', secao: 'Operação' },
    ...(DEMO_ACTIVA ? [{ para: '/nossa/demo', rotulo: 'Demonstração', icone: 'consola', codigo: 'D01', secao: 'Demonstração', so: 'Gestor' } as Item] : []),
  ],
  inspector: [
    { para: '/inspector', rotulo: 'O meu trabalho', curto: 'Trabalho', icone: 'casa', codigo: 'I01', fim: true, secao: 'Principal' },
    { para: '/inspector/sincronizacao', rotulo: 'Sincronização', icone: 'servidor', codigo: 'I08', secao: 'Principal' },
  ],
}

const AREA: Record<Perfil, [string, NomeIcone]> = { agricultor: ['Agricultor', 'escudo'], nossa: ['Funcionário NOSSA', 'edificio'], inspector: ['Inspector', 'lista'] }

function Navegacao({ itens, rotulo, onEscolher }: { itens: Item[]; rotulo: string; onEscolher?: () => void }) {
  return (
    <nav aria-label={rotulo} className="nav-lateral">
      <ul>{itens.map((i, n) => <Fragment key={i.para}>
        {(n === 0 || itens[n - 1].secao !== i.secao) && <li className="nav-grupo-titulo" aria-hidden="true">{i.secao}</li>}
        <li><NavLink to={i.para} end={i.fim} onClick={onEscolher}><Icone nome={i.icone} /><span>{i.rotulo}</span></NavLink></li>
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

/** Iniciais do nome, ignorando prefixos como "[DEMO]" e sinais. */
function iniciais(nome: string) {
  return nome.replace(/\[[^\]]*\]/g, ' ').split(/[^\p{L}]+/u).filter(Boolean).slice(0, 2).map((p) => p[0]).join('').toUpperCase() || '—'
}

/** Menu completo em ecrã estreito: painel modal (dialog nativo, com Esc e foco preso). */
function MenuMovel({ perfil, itens, area, nome, papel }: { perfil: Perfil; itens: Item[]; area: string; nome: string; papel: string }) {
  const ref = useRef<HTMLDialogElement>(null)
  const [aberto, setAberto] = useState(false)
  const { pathname } = useLocation()
  useEffect(() => { ref.current?.close() }, [pathname])
  const atalhos = itens.filter((i) => ATALHOS[perfil].includes(i.para))
  return (
    <>
      <nav aria-label="Menu principal" className="nav-baixo"><ul style={{ gridTemplateColumns: `repeat(${atalhos.length + 1}, 1fr)` }}>
        {atalhos.map((i) => <li key={i.para}><NavLink to={i.para} end={i.fim}><Icone nome={i.icone} /><span>{i.curto ?? i.rotulo}</span></NavLink></li>)}
        <li><button type="button" className="nav-baixo-menu" aria-haspopup="dialog" aria-expanded={aberto} onClick={() => { ref.current?.showModal(); setAberto(true) }}><Icone nome="menu" /><span>Menu</span></button></li>
      </ul></nav>
      <dialog ref={ref} className="menu-movel" aria-label={`Menu de ${area}`} onClose={() => setAberto(false)} onClick={(e) => { if (e.target === ref.current) ref.current?.close() }}>
        <div className="menu-movel-cabeca">
          <span><small>{area}</small><strong>{nome}</strong>{papel && <small>{papel}</small>}</span>
          <button type="button" className="botao botao-sec" onClick={() => ref.current?.close()} aria-label="Fechar menu"><Icone nome="cruz" /></button>
        </div>
        <Navegacao itens={itens} rotulo={`Menu de ${area}`} onEscolher={() => ref.current?.close()} />
        <div className="menu-movel-rodape"><BotaoSair /></div>
      </dialog>
    </>
  )
}


export function BotaoSair() {
  const navegar = useNavigate()
  return <button className="botao-texto botao-sair" onClick={() => { void terminarSessao().then(() => navegar('/entrar', { replace: true })) }}><Icone nome="sair" tamanho={18} /> Terminar sessão</button>
}

/** Guarda de rota: sem sessão → entrada; sessão de outra área → a sua área inicial. */
export function Layout({ perfil }: { perfil: Perfil }) {
  const s = useSessao()
  const ref = useFocoNoConteudo()
  const itens = ITENS[perfil].filter((i) => !i.so || s.papel === i.so)
  const ecra = useEcraActual(itens)
  if (s.estado === 'a-verificar') return <main id="conteudo" className="principal pilha"><Carregando texto="A retomar a sessão…" /></main>
  if (s.estado !== 'autenticado') return <Navigate to="/entrar" replace />
  if (s.perfil !== perfil) return <Navigate to={s.perfil ? `/${s.perfil}` : '/'} replace />
  const [area, icone] = AREA[perfil]
  return (
    <div className={`shell ${perfil === 'agricultor' ? 'shell-agricultor' : `shell-trabalho shell-trabalho-${perfil}`}`}>
      <header className="topo">
        <div className="dashboard-top-title">{ecra.codigo && <span className="dashboard-top-code">{ecra.codigo}</span>}<div><h1>{ecra.rotulo || area}</h1><p>{perfil === 'agricultor' && ecra.codigo === 'A04' ? 'Chuva observada e dados da apólice' : perfil === 'agricultor' && ecra.codigo === 'A05' ? 'Calcule a sua protecção' : perfil === 'agricultor' && ecra.codigo === 'A06' ? 'Reveja antes de aceitar' : perfil === 'agricultor' && ecra.codigo === 'A07' ? 'Pagamento simulado' : perfil === 'agricultor' && ecra.codigo === 'A08' ? 'Contratos e documentos' : perfil === 'agricultor' && ecra.codigo === 'A09' ? 'Cálculos e pagamentos' : perfil === 'agricultor' && ecra.codigo === 'A10' ? 'Peça apoio à NOSSA' : perfil === 'agricultor' && ecra.codigo === 'A11' ? 'Acompanhe pedidos e visitas' : perfil === 'agricultor' && ecra.codigo === 'A12' ? 'Dados, ajuda e preferências' : perfil === 'nossa' && ecra.codigo === 'N02' ? 'Clientes e fazendas' : perfil === 'nossa' && ecra.codigo === 'N04' ? 'Modelos, regras e versões' : `${area}${s.papel && perfil === 'nossa' ? ` · ${ROTULO_PAPEL[s.papel]}` : ''}`}</p></div></div>
        <div className="topo-accoes"><span className="header-avatar" title={s.nome} aria-label={`Sessão de ${s.nome}`}>{iniciais(s.nome)}</span></div>
      </header>
      <aside className="lateral">
        <div className="lateral-marca"><span className="marca-simbolo"><Icone nome="escudo" tamanho={26} /></span><span><strong>AgroProtecção</strong><small>PARAMÉTRICA ANGOLA</small></span></div>
        <div className="area-perfil"><Icone nome={icone} tamanho={24} /><span><small>{s.nome}</small><strong>{s.papel ? ROTULO_PAPEL[s.papel] : area}</strong></span></div>
        <Navegacao itens={itens} rotulo={`Menu de ${area}`} />
        <div className="lateral-rodape"><BotaoSair /></div>
      </aside>
      <main id="conteudo" ref={ref} tabIndex={-1} className="principal"><Outlet /></main>
      <MenuMovel perfil={perfil} itens={itens} area={area} nome={s.nome} papel={s.papel && perfil === 'nossa' ? ROTULO_PAPEL[s.papel] : ''} />
    </div>
  )
}
