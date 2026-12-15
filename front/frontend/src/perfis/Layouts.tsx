import { NavLink, Navigate, Outlet, useLocation } from 'react-router'
import { useEffect, useRef } from 'react'
import { BotaoSair, ConsolaDemo, SeletorPerfil } from '../componentes/Global'
import { Icone, type NomeIcone } from '../componentes/Icone'
import { BadgeApolice } from '../componentes/EstadoBadge'
import { useSessao, type Perfil } from '../estado/sessao'
import { data, dataHora, hoje } from '../dominio/formato'
import { ProvedorAgricultor, useAgricultor } from './agricultor/contexto'

type Item = { para: string; rotulo: string; icone: NomeIcone; fim?: boolean }

function Navegacao({ itens, rotulo, classe }: { itens: Item[]; rotulo: string; classe: string }) {
  return (
    <nav aria-label={rotulo} className={classe}>
      <ul>
        {itens.map((i) => <li key={i.para}><NavLink to={i.para} end={i.fim}><Icone nome={i.icone} /><span>{i.rotulo}</span></NavLink></li>)}
      </ul>
    </nav>
  )
}

/** Foco no título a cada mudança de ecrã (leitores de ecrã e teclado). */
function useFocoNoTitulo() {
  const { pathname } = useLocation()
  const ref = useRef<HTMLElement>(null)
  useEffect(() => {
    const h1 = ref.current?.querySelector('h1')
    if (h1) { h1.setAttribute('tabindex', '-1'); h1.focus({ preventScroll: false }) }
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
  { para: '/agricultor', rotulo: 'Início', icone: 'casa', fim: true },
  { para: '/agricultor/apolices', rotulo: 'O meu seguro', icone: 'escudo' },
  { para: '/agricultor/clima', rotulo: 'Quanto choveu', icone: 'chuva' },
  { para: '/agricultor/indemnizacoes', rotulo: 'Quanto vou receber', icone: 'moeda' },
  { para: '/agricultor/ajuda', rotulo: 'Ajuda', icone: 'ajuda' },
]
const ITENS_AGRICULTOR_EXTRA: Item[] = [
  { para: '/agricultor/simular', rotulo: 'Simular seguro', icone: 'mais' },
  { para: '/agricultor/fazendas', rotulo: 'Fazendas e parcelas', icone: 'mapa' },
  { para: '/agricultor/problema', rotulo: 'Comunicar problema', icone: 'mensagem' },
  { para: '/agricultor/avisos', rotulo: 'Avisos', icone: 'sino' },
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

function UltimoAviso() {
  const { ultimaNotificacao: n } = useAgricultor()
  if (!n) return <p className="secundario pequeno">Sem avisos novos.</p>
  return <div className="ultimo-aviso"><p className="pequeno secundario">{dataHora(n.criadaEm)}</p><p><strong>{n.titulo}</strong></p><p className="pequeno">{n.mensagem}</p></div>
}

export function LayoutAgricultor() {
  const ref = useFocoNoTitulo()
  return (
    <Guarda perfil="agricultor">
      <ProvedorAgricultor>
        <div className="shell shell-agricultor">
          <header className="topo">
            <div className="marca"><Icone nome="escudo" tamanho={24} /> <span>Seguro de chuva <span className="secundario">NOSSA</span></span></div>
            <div className="topo-accoes"><SeletorPerfil /><Sino /></div>
          </header>
          <div className="contexto-movel"><ContextoAgricultor compacto /></div>
          <aside className="lateral">
            <div className="lateral-marca"><span className="marca-simbolo"><Icone nome="escudo" tamanho={26} /></span><span><strong>AgroProtecção</strong><small>PARAMÉTRICA ANGOLA</small></span></div>
            <div className="area-perfil"><Icone nome="escudo" tamanho={24} /><span><small>Área de</small><strong>Agricultor</strong></span></div>
            <Navegacao itens={[...ITENS_AGRICULTOR, ...ITENS_AGRICULTOR_EXTRA]} rotulo="Menu do agricultor" classe="nav-lateral" />
            <div className="lateral-rodape"><ConsolaDemo /><BotaoSair /></div>
          </aside>
          <main id="conteudo" ref={ref} className="principal"><Outlet /></main>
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
  { para: '/nossa', rotulo: 'Visão geral', icone: 'grafico', fim: true },
  { para: '/nossa/eventos', rotulo: 'Eventos e decisões', icone: 'chuva' },
  { para: '/nossa/casos', rotulo: 'Casos', icone: 'mensagem' },
  { para: '/nossa/indemnizacoes', rotulo: 'Indemnizações', icone: 'moeda' },
  { para: '/nossa/clima', rotulo: 'Clima e dados', icone: 'servidor' },
  { para: '/nossa/apolices', rotulo: 'Propostas e apólices', icone: 'documento' },
  { para: '/nossa/agricultores', rotulo: 'Agricultores', icone: 'pessoa' },
  { para: '/nossa/parametros', rotulo: 'Produtos e parâmetros', icone: 'parametros' },
  { para: '/nossa/provincias', rotulo: 'Por província', icone: 'mapa' },
  { para: '/nossa/auditoria', rotulo: 'Auditoria', icone: 'lista' },
]

export function LayoutTrabalho({ perfil }: { perfil: 'nossa' | 'inspector' }) {
  const ref = useFocoNoTitulo()
  const s = useSessao()
  const itens = perfil === 'nossa' ? ITENS_NOSSA : [{ para: '/inspector', rotulo: 'O meu trabalho', icone: 'lista' as const, fim: true }]
  return (
    <Guarda perfil={perfil}>
      <div className={`shell shell-trabalho shell-trabalho-${perfil}`}>
        <header className="topo">
          <div className="marca"><Icone nome="escudo" tamanho={24} /> <span>{perfil === 'nossa' ? 'NOSSA · Seguro paramétrico' : 'Inspecção técnica'}</span></div>
          <div className="topo-accoes"><span className="pequeno secundario">{s.nome} · {data(hoje())}</span><SeletorPerfil /></div>
        </header>
        <aside className="lateral">
          <div className="lateral-marca"><span className="marca-simbolo"><Icone nome="escudo" tamanho={26} /></span><span><strong>AgroProtecção</strong><small>PARAMÉTRICA ANGOLA</small></span></div>
          <div className="area-perfil"><Icone nome={perfil === 'nossa' ? 'servidor' : 'lista'} tamanho={24} /><span><small>Área de</small><strong>{perfil === 'nossa' ? 'Funcionário NOSSA' : 'Inspector'}</strong></span></div>
          <Navegacao itens={itens} rotulo={perfil === 'nossa' ? 'Menu NOSSA' : 'Menu do inspector'} classe="nav-lateral" />
          <div className="lateral-rodape"><ConsolaDemo /><BotaoSair /></div>
        </aside>
        <main id="conteudo" ref={ref} className="principal"><Outlet /></main>
      </div>
    </Guarda>
  )
}
