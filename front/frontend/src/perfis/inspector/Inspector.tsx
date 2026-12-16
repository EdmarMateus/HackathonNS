import { useEffect, useRef, useState } from 'react'
import { Link, useParams, useSearchParams } from 'react-router'
import { api, ApiErro } from '../../api'
import type { Missao, RelatorioTecnico } from '../../api/tipos'
import { Conteudo } from '../../componentes/Estados'
import { EstadoBadge } from '../../componentes/EstadoBadge'
import { Icone } from '../../componentes/Icone'
import { Campo } from '../../componentes/Campo'
import { usePedido } from '../../hooks/usePedido'
import { armazenamento } from '../../estado/store'
import { dadosMudaram, mostrarToast } from '../../estado/dados'
import { data, dataHora, hoje } from '../../dominio/formato'
import { useSessao } from '../../estado/sessao'
import { CalculoApolice } from '../nossa/Eventos'
import { carregarMissaoInspector, carregarMissoesInspector } from './dados'
import './inspector.css'

const BADGE: Record<Missao['estado'], ['milho' | 'chuva' | 'folha', 'relogio' | 'lupa' | 'certo', string]> = {
  Atribuida: ['milho', 'relogio', 'Atribuída'],
  EmCurso: ['chuva', 'lupa', 'Em curso'],
  RelatorioEnviado: ['folha', 'certo', 'Relatório enviado'],
}

const ETAPAS = [
  { id: 'detalhe', nome: 'Detalhe da missão' },
  { id: 'preparacao', nome: 'Preparação da visita' },
  { id: 'visita', nome: 'Visita de campo' },
  { id: 'evidencias', nome: 'Evidências' },
  { id: 'relatorio', nome: 'Relatório' },
  { id: 'complementos', nome: 'Complementos' },
  { id: 'sincronizacao', nome: 'Sincronização' },
] as const

type EtapaId = typeof ETAPAS[number]['id']
type RascunhoMissao = {
  relatorio: RelatorioTecnico
  preparacao: Record<string, boolean>
  chegada: boolean
  visitaIniciada: boolean
  impedimento: string
}

const MESES_CURTOS = ['JAN', 'FEV', 'MAR', 'ABR', 'MAI', 'JUN', 'JUL', 'AGO', 'SET', 'OUT', 'NOV', 'DEZ']

function dataAgenda(iso: string) {
  const [ano, mes, dia] = iso.split('-').map(Number)
  if (!ano || !mes || !dia) return { dia: '—', mes: '' }
  return { dia: String(dia).padStart(2, '0'), mes: MESES_CURTOS[mes - 1] }
}

function temRascunho(id: string) {
  const r = lerRascunho(id)
  return !r.relatorio.sincronizado && !!(r.chegada || r.visitaIniciada || r.impedimento || r.relatorio.observacaoDirecta || r.relatorio.relatoAgricultor || r.relatorio.limitacoes || r.relatorio.conclusaoTecnica)
}

const CHECKLIST = [
  ['contacto', 'Contacto confirmado'],
  ['acesso', 'Acesso ao local validado'],
  ['identificacao', 'Colete e identificação preparados'],
  ['telemovel', 'Telemóvel carregado'],
  ['offline', 'Pacote offline da missão'],
] as const

const CONCLUSOES_TECNICAS = [
  'Evidência consistente com défice de precipitação',
  'Sem evidência de défice de precipitação',
  'Visita inconclusiva — evidência insuficiente',
]

function relatorioVazio(): RelatorioTecnico {
  return { dataVisita: hoje(), observacaoDirecta: '', relatoAgricultor: '', limitacoes: '', conclusaoTecnica: '' }
}

function chaveMissao(id: string) { return `cadelabs.inspector.missao.${id}` }

function lerRascunho(id: string): RascunhoMissao {
  const anterior = armazenamento.ler<RelatorioTecnico | null>(`cadelabs.relatorio.${id}`, null)
  const guardado = armazenamento.ler<RascunhoMissao | null>(chaveMissao(id), null)
  if (guardado) return guardado
  const inicial: RascunhoMissao = {
    relatorio: anterior ?? relatorioVazio(), preparacao: {}, chegada: false, visitaIniciada: false, impedimento: '',
  }
  armazenamento.gravar(chaveMissao(id), inicial)
  return inicial
}

export function Missoes() {
  const lista = usePedido<Missao[]>(carregarMissoesInspector, [])
  const sessao = useSessao()
  const [online, setOnline] = useState(() => navigator.onLine)
  useEffect(() => {
    const actualizar = () => setOnline(navigator.onLine)
    window.addEventListener('online', actualizar)
    window.addEventListener('offline', actualizar)
    return () => { window.removeEventListener('online', actualizar); window.removeEventListener('offline', actualizar) }
  }, [])
  const nome = sessao.nome.replace('[DEMO] ', '').trim().split(/\s+/)[0] || 'Inspector'
  return (
    <div className="pilha-g inspector-dashboard">
      <Conteudo pedido={lista}>
        {(missoes) => {
          const tarefas = [...missoes].filter((m) => m.estado !== 'RelatorioEnviado').sort((a, b) => a.prazo.localeCompare(b.prazo)).slice(0, 3)
          const rascunhos = missoes.filter((m) => temRascunho(m.id)).length
          return (
            <div className="inspector-dashboard-grelha">
              <section className="inspector-hero">
                <div><p className="dashboard-kicker">BOM DIA, {nome.toLocaleUpperCase('pt-AO')}</p><h2>O seu trabalho está em dia.</h2><p><Icone nome={api.origem === 'mock' ? 'info' : online ? 'servidor' : 'info'} tamanho={16} /> {api.origem === 'mock' ? 'Modo de demonstração · dados de exemplo' : online ? 'Ligação disponível · trabalho acessível offline' : 'Sem ligação · pode continuar no dispositivo'}</p></div>
                <div className="inspector-data-hoje"><strong>{new Date().getDate()}</strong><span>{MESES_CURTOS[new Date().getMonth()]}</span></div>
              </section>
              <div className="inspector-metricas">
                <article className="bloco"><span>Missões atribuídas</span><strong>{missoes.length}</strong><small>{missoes.filter((m) => m.estado === 'Atribuida').length} por iniciar</small></article>
                <article className="bloco"><span>Visitas agendadas</span><strong>{missoes.filter((m) => m.estado !== 'RelatorioEnviado').length}</strong><small>{missoes.filter((m) => m.estado === 'EmCurso').length} em curso</small></article>
                <article className="bloco"><span>Rascunhos locais</span><strong>{rascunhos}</strong><small>{rascunhos ? <EstadoBadge tom="milho" icone="relogio">Por enviar</EstadoBadge> : 'Guardados neste dispositivo'}</small></article>
              </div>
              <section className="bloco inspector-tarefas" aria-labelledby="t-tarefas-inspector">
                <header><div><h2 id="t-tarefas-inspector">Próximas tarefas</h2></div><Link to="/inspector">Ver agenda</Link></header>
                <ul className="inspector-lista-missoes">{tarefas.length ? tarefas.map((m) => {
                  const [tom, icone, estado] = BADGE[m.estado]
                  const quando = dataAgenda(m.prazo)
                  return <li key={m.id}><Link className="inspector-missao-linha" to={`/inspector/missoes/${m.id}`}>
                    <span className={`inspector-data-missao ${m.estado === 'RelatorioEnviado' ? 'concluida' : ''}`}><strong>{quando.dia}</strong><small>{quando.mes}</small></span>
                    <span className="inspector-missao-info"><strong>Visita · {m.fazendaNome}</strong><span>{m.municipio} · prazo {data(m.prazo)}</span></span>
                    <EstadoBadge tom={tom} icone={icone}>{m.estado === 'Atribuida' ? 'Por confirmar' : estado}</EstadoBadge>
                  </Link></li>
                }) : <li className="inspector-agenda-vazia">{missoes.length ? 'Não há visitas pendentes. Os relatórios enviados estão sincronizados.' : 'Ainda não tem missões atribuídas. Quando a NOSSA lhe atribuir uma vistoria, ela aparecerá aqui.'}</li>}</ul>
              </section>
            </div>
          )
        }}
      </Conteudo>
    </div>
  )
}

export function MissaoDetalhe() {
  const { id = '' } = useParams()
  const [params, setParams] = useSearchParams()
  const missao = usePedido<Missao | null>((signal) => carregarMissaoInspector(id, signal), [id])
  const etapaParam = params.get('etapa') as EtapaId | null
  const etapa: EtapaId = ETAPAS.some((x) => x.id === etapaParam) ? etapaParam! : 'detalhe'
  const indice = ETAPAS.findIndex((x) => x.id === etapa)
  const [rascunho, setRascunho] = useState<RascunhoMissao>(() => lerRascunho(id))
  const [erro, setErro] = useState('')
  const [estadoSync, setEstadoSync] = useState<'pronto' | 'a-enviar' | 'erro'>('pronto')
  const [fotografias, setFotografias] = useState<File[]>([])
  const urls = useRef(new Map<File, string>())
  const [online, setOnline] = useState(() => navigator.onLine)

  useEffect(() => {
    urls.current.forEach((url) => URL.revokeObjectURL(url))
    urls.current.clear()
    setRascunho(lerRascunho(id))
    setFotografias([])
    setErro('')
  }, [id])
  useEffect(() => {
    const actualizar = () => setOnline(navigator.onLine)
    window.addEventListener('online', actualizar)
    window.addEventListener('offline', actualizar)
    return () => {
      window.removeEventListener('online', actualizar)
      window.removeEventListener('offline', actualizar)
      urls.current.forEach((url) => URL.revokeObjectURL(url))
      urls.current.clear()
    }
  }, [])
  useEffect(() => {
    if (missao.dados?.relatorio) setRascunho((actual) => guardarRascunho(id, { ...actual, relatorio: missao.dados!.relatorio! }))
  }, [id, missao.dados?.relatorio])

  function mudar(patch: Partial<RascunhoMissao>) {
    setRascunho((actual) => guardarRascunho(id, { ...actual, ...patch }))
  }
  function mudarRelatorio(patch: Partial<RelatorioTecnico>) {
    mudar({ relatorio: { ...rascunho.relatorio, ...patch } })
  }
  function irPara(alvo: EtapaId) {
    setErro('')
    setParams({ etapa: alvo })
  }
  function seguinte() { if (indice < ETAPAS.length - 1) irPara(ETAPAS[indice + 1].id) }
  function anterior() { if (indice > 0) irPara(ETAPAS[indice - 1].id) }

  function anexar(files: FileList | null) {
    const novos = Array.from(files ?? []).filter((f) => f.type.startsWith('image/'))
    const restantes = Math.max(0, 6 - fotografias.length)
    if (novos.length !== (files?.length ?? 0)) setErro('Só pode adicionar fotografias neste espaço.')
    else if (novos.length > restantes) setErro('A missão permite até 6 fotografias. Remova uma imagem para adicionar outra.')
    else setErro('')
    setFotografias((actual) => [...actual, ...novos.slice(0, restantes)])
  }
  function removerFoto(file: File) {
    const url = urls.current.get(file)
    if (url) URL.revokeObjectURL(url)
    urls.current.delete(file)
    setFotografias((actual) => actual.filter((f) => f !== file))
  }
  function urlFoto(file: File) {
    if (!urls.current.has(file)) urls.current.set(file, URL.createObjectURL(file))
    return urls.current.get(file)!
  }

  async function sincronizar(k: Missao) {
    if (!rascunho.relatorio.observacaoDirecta.trim() || !rascunho.relatorio.conclusaoTecnica.trim()) {
      irPara('relatorio')
      setErro('Preencha a observação directa e a conclusão técnica antes de sincronizar.')
      return
    }
    setEstadoSync('a-enviar'); setErro('')
    try {
      await api.enviarRelatorio(k.id, rascunho.relatorio)
      armazenamento.gravar(chaveMissao(id), { ...rascunho, relatorio: { ...rascunho.relatorio, sincronizado: true } })
      armazenamento.gravar(`cadelabs.relatorio.${id}`, relatorioVazio())
      dadosMudaram()
      missao.recarregar()
      mostrarToast({ titulo: 'Relatório sincronizado com a NOSSA', tom: 'folha' })
      setEstadoSync('pronto')
    } catch (x) {
      setEstadoSync('erro')
      setErro(x instanceof ApiErro ? x.message : 'Sem ligação. O relatório continua guardado neste aparelho.')
    }
  }

  return (
    <Conteudo pedido={missao} vazio={(k) => k ? null : <div className="bloco inspector-vazio"><h1>Missão não encontrada</h1><Link to="/inspector">Voltar ao meu trabalho</Link></div>}>
      {(k) => {
        const relatorioServidor = k!.relatorio
        const relatorio = relatorioServidor ?? rascunho.relatorio
        const completo = k!.estado === 'RelatorioEnviado' && !!relatorioServidor
        const progresso = completo ? ETAPAS.length : Math.max(indice, k!.estado === 'EmCurso' ? 2 : 0)
        return <div className="inspector-fluxo">
          <div className="inspector-fluxo-coluna">
            <section className="bloco inspector-etapa-card">
              <header className="inspector-etapa-cabecalho"><div><p className="pagina-kicker">MISSÃO {k!.codigo}</p><h2>{ETAPAS[indice].nome}</h2><p className="secundario">{k!.fazendaNome} · {k!.municipio}, {k!.provinciaNome}</p></div><EstadoBadge tom={completo ? 'folha' : 'milho'} icone={completo ? 'certo' : 'relogio'}>{completo ? 'Sincronizada' : 'Guardado neste dispositivo'}</EstadoBadge></header>

              {etapa === 'detalhe' && <DetalheMissao missao={k!} onContinuar={seguinte} />}
              {etapa === 'preparacao' && <Preparacao rascunho={rascunho} onMudar={mudar} onAnterior={anterior} onContinuar={seguinte} />}
              {etapa === 'visita' && <Visita missao={k!} rascunho={rascunho} onMudar={mudar} onMudarRelatorio={mudarRelatorio} onAnterior={anterior} onContinuar={seguinte} />}
              {etapa === 'evidencias' && <Evidencias fotografias={fotografias} urlFoto={urlFoto} onAnexar={anexar} onRemover={removerFoto} observacao={rascunho.relatorio.observacaoDirecta} onMudarObservacao={(v) => mudarRelatorio({ observacaoDirecta: v })} erro={erro} onAnterior={anterior} onContinuar={seguinte} />}
              {etapa === 'relatorio' && <Relatorio relatorio={relatorio} servidor={!!relatorioServidor} onMudar={mudarRelatorio} erro={erro} onAnterior={anterior} onContinuar={seguinte} />}
              {etapa === 'complementos' && <Complementos onAnterior={anterior} onContinuar={seguinte} />}
              {etapa === 'sincronizacao' && <Sincronizacao missao={k!} relatorio={relatorio} online={online} estado={estadoSync} erro={erro} onAnterior={anterior} onSincronizar={() => sincronizar(k!)} />}
            </section>
            {etapa === 'detalhe' && k!.apoliceId && <details className="bloco inspector-apolice"><summary>Ver dados da apólice e cálculo</summary><CalculoApolice id={k!.apoliceId} semLigacoes /></details>}
          </div>
          <aside className="bloco inspector-progresso" aria-label="Progresso da missão">
            <p className="pagina-kicker">PROGRESSO DA MISSÃO</p>
            <ol>{ETAPAS.map((item, i) => <li key={item.id} className={i < progresso ? 'feito' : i === indice ? 'actual' : ''}><button type="button" onClick={() => irPara(item.id)} aria-current={i === indice ? 'step' : undefined}><span className="inspector-passo-icone"><Icone nome={i < progresso ? 'certo' : i === 0 ? 'lista' : 'relogio'} tamanho={16} /></span><span><strong>{item.nome}</strong><small>{i < progresso ? 'Concluído' : i === indice ? 'Em curso' : 'Por iniciar'}</small></span></button></li>)}</ol>
            <div className={`inspector-conexao ${online ? 'ligado' : 'desligado'}`}><Icone nome={online ? 'certo' : 'info'} tamanho={17} /><span><strong>{online ? 'Modo offline disponível' : 'Sem ligação à internet'}</strong><small>{online ? 'O rascunho fica guardado neste aparelho até sincronizar.' : 'Pode continuar. O relatório fica guardado neste aparelho.'}</small></span></div>
          </aside>
        </div>
      }}
    </Conteudo>
  )
}

function guardarRascunho(id: string, draft: RascunhoMissao) {
  armazenamento.gravar(chaveMissao(id), draft)
  armazenamento.gravar(`cadelabs.relatorio.${id}`, draft.relatorio)
  return draft
}

function DetalheMissao({ missao, onContinuar }: { missao: Missao; onContinuar: () => void }) {
  return <>
    <div className="inspector-mapa-esquematico" role="img" aria-label={`Mapa esquemático da zona da missão, em ${missao.municipio}, ${missao.provinciaNome}`}><span className="inspector-caminho" /><i className="zona zona-a" /><i className="zona zona-b" /><i className="zona zona-c" /><span className="inspector-marcador"><Icone nome="localizacao" tamanho={19} /></span><span className="inspector-mapa-legenda"><Icone nome="localizacao" tamanho={14} /> {missao.fazendaNome}</span></div>
    <dl className="inspector-detalhes-missao">
      <div><dt><Icone nome="aviso" /> Objectivo da visita</dt><dd>{missao.motivo}</dd></div>
      <div><dt><Icone nome="pessoa" /> Contacto autorizado</dt><dd>{missao.agricultorNome}</dd></div>
      <div><dt><Icone nome="relogio" /> Data proposta</dt><dd>Até {data(missao.prazo)}</dd></div>
      <div><dt><Icone nome="mapa" /> Local</dt><dd>{missao.fazendaNome} · {missao.municipio}, {missao.provinciaNome}</dd></div>
    </dl>
    <p className="inspector-nota-mapa">Mapa esquemático da zona. A missão não inclui coordenadas GPS.</p>
    <EtapaAccoes onContinuar={onContinuar} texto="Preparar visita" />
  </>
}

function Preparacao({ rascunho, onMudar, onAnterior, onContinuar }: { rascunho: RascunhoMissao; onMudar: (p: Partial<RascunhoMissao>) => void; onAnterior: () => void; onContinuar: () => void }) {
  function marcar(id: string, valor: boolean) { onMudar({ preparacao: { ...rascunho.preparacao, [id]: valor } }) }
  return <>
    <p className="inspector-intro">Confirme os pontos essenciais antes de sair para a lavra.</p>
    <div className="inspector-checklist">{CHECKLIST.map(([id, texto]) => <label key={id} className="inspector-check-item"><input type="checkbox" checked={!!rascunho.preparacao[id]} onChange={(e) => marcar(id, e.target.checked)} /><strong>{texto}</strong><small>{rascunho.preparacao[id] ? 'Concluído' : 'Por preparar'}</small></label>)}</div>
    <EtapaAccoes onAnterior={onAnterior} onContinuar={onContinuar} texto="Iniciar visita" />
  </>
}

function Visita({ missao, rascunho, onMudar, onMudarRelatorio, onAnterior, onContinuar }: { missao: Missao; rascunho: RascunhoMissao; onMudar: (p: Partial<RascunhoMissao>) => void; onMudarRelatorio: (p: Partial<RelatorioTecnico>) => void; onAnterior: () => void; onContinuar: () => void }) {
  const [precisao, setPrecisao] = useState<number | null>(null)
  const [aLocalizar, setALocalizar] = useState(false)
  const [erroLocalizacao, setErroLocalizacao] = useState('')
  const [impedimentoAberto, setImpedimentoAberto] = useState(!!rascunho.impedimento)
  function registarChegada() {
    if (!navigator.geolocation) { setErroLocalizacao('Este dispositivo não disponibiliza GPS. Pode registar a chegada manualmente.'); return }
    setALocalizar(true); setErroLocalizacao('')
    navigator.geolocation.getCurrentPosition((posicao) => {
      setPrecisao(Math.round(posicao.coords.accuracy))
      onMudar({ chegada: true })
      setALocalizar(false)
    }, () => {
      setErroLocalizacao('Não foi possível obter a localização. Pode registar a chegada manualmente.')
      setALocalizar(false)
    }, { enableHighAccuracy: true, timeout: 12000, maximumAge: 0 })
  }
  return <>
    <div className="inspector-mapa-esquematico inspector-mapa-compacto" role="img" aria-label={`Mapa esquemático da zona de visita em ${missao.municipio}, ${missao.provinciaNome}`}><span className="inspector-caminho" /><i className="zona zona-a" /><i className="zona zona-b" /><i className="zona zona-c" /><span className="inspector-marcador"><Icone nome="localizacao" tamanho={19} /></span></div>
    <div className="inspector-chegada"><div className="inspector-localizacao-disponivel"><Icone nome="localizacao" /><span><strong>{precisao !== null ? 'Localização disponível' : rascunho.chegada ? 'Chegada registada' : 'Localização por confirmar'}</strong><small>{precisao !== null ? `Precisão aproximada: ${precisao} metros` : `${missao.municipio}, ${missao.provinciaNome}`}</small></span></div><button type="button" className="botao" onClick={registarChegada} disabled={aLocalizar || rascunho.chegada}>{aLocalizar ? 'A obter localização…' : rascunho.chegada ? 'Chegada registada' : 'Registar chegada'}</button></div>
    {erroLocalizacao && <p className="erro-texto" role="alert">{erroLocalizacao} <button type="button" className="botao-texto" onClick={() => { onMudar({ chegada: true }); setErroLocalizacao('') }}>Registar manualmente</button></p>}
    <div className="inspector-opcoes-visita">
      <button type="button" className={rascunho.visitaIniciada ? 'seleccionado' : ''} onClick={() => onMudar({ visitaIniciada: true })}><Icone nome="certo" /><strong>{rascunho.visitaIniciada ? 'Visita iniciada' : 'Iniciar visita'}</strong><span>{rascunho.visitaIniciada ? 'Condições seguras' : 'Registar início no terreno'}</span></button>
      <button type="button" className={impedimentoAberto ? 'seleccionado' : ''} onClick={() => setImpedimentoAberto(!impedimentoAberto)}><Icone nome="aviso" /><strong>Registar impedimento</strong><span>{rascunho.impedimento ? 'Impedimento anotado' : 'Ausência, acesso ou segurança'}</span></button>
    </div>
    <Campo rotulo="Data da visita" tipo="date" valor={rascunho.relatorio.dataVisita} onMudar={(v) => onMudarRelatorio({ dataVisita: v })} />
    {impedimentoAberto && <AreaTexto id="impedimento" rotulo="Descreva o impedimento" valor={rascunho.impedimento} onMudar={(v) => { onMudar({ impedimento: v }); onMudarRelatorio({ limitacoes: v }) }} ajuda="Registe se não conseguiu aceder à parcela ou concluir a visita. Esta nota também segue nas limitações do relatório." />}
    <EtapaAccoes onAnterior={onAnterior} onContinuar={onContinuar} texto="Registar evidências" />
  </>
}

function Evidencias({ fotografias, urlFoto, onAnexar, onRemover, observacao, onMudarObservacao, erro, onAnterior, onContinuar }: { fotografias: File[]; urlFoto: (file: File) => string; onAnexar: (files: FileList | null) => void; onRemover: (file: File) => void; observacao: string; onMudarObservacao: (v: string) => void; erro: string; onAnterior: () => void; onContinuar: () => void }) {
  return <>
    <p className="inspector-intro">Fotografias e observações recolhidas no terreno.</p>
    <div className="inspector-evidencias-grelha"><label className="inspector-upload"><input type="file" accept="image/*" multiple onChange={(e) => onAnexar(e.target.files)} /><span className="inspector-upload-icone"><Icone nome="camera" tamanho={22} /></span><strong>Adicionar fotografia</strong><small>{fotografias.length} de 6 adicionadas · nesta sessão</small></label>
    {fotografias.length > 0 ? <div className="inspector-fotos">{fotografias.map((f) => <figure key={`${f.name}-${f.lastModified}`}><img src={urlFoto(f)} alt={`Evidência: ${f.name}`} /><figcaption>{f.name}<button type="button" className="botao-texto" onClick={() => onRemover(f)}>Remover</button></figcaption></figure>)}</div> : null}</div>
    {erro && <p className="erro-texto" role="alert">{erro}</p>}
    <AreaTexto id="observacao-campo" rotulo="Observação de campo" valor={observacao} onMudar={onMudarObservacao} ajuda="Descreva o que vê na parcela; esta observação também fica no relatório técnico." />
    <EtapaAccoes onAnterior={onAnterior} onContinuar={onContinuar} texto="Preparar relatório" />
  </>
}

function Relatorio({ relatorio, servidor, onMudar, erro, onAnterior, onContinuar }: { relatorio: RelatorioTecnico; servidor: boolean; onMudar: (p: Partial<RelatorioTecnico>) => void; erro: string; onAnterior: () => void; onContinuar: () => void }) {
  if (servidor) return <section className="inspector-relatorio-enviado" role="status"><EstadoBadge tom="folha" icone="certo">Relatório sincronizado</EstadoBadge><dl className="inspector-relatorio-dl"><div><dt>Data da visita</dt><dd>{data(relatorio.dataVisita)}</dd></div><div><dt>Observação directa</dt><dd>{relatorio.observacaoDirecta}</dd></div><div><dt>Relato do agricultor</dt><dd>{relatorio.relatoAgricultor || '—'}</dd></div><div><dt>Limitações</dt><dd>{relatorio.limitacoes || '—'}</dd></div><div><dt>Conclusão técnica</dt><dd>{relatorio.conclusaoTecnica}</dd></div></dl><EtapaAccoes onAnterior={onAnterior} onContinuar={onContinuar} texto="Ver complementos" /></section>
  return <>
    <AreaTexto id="obs" rotulo="Constatações" valor={relatorio.observacaoDirecta} onMudar={(v) => onMudar({ observacaoDirecta: v })} ajuda="Descreva o estado da cultura e os sinais observados no terreno." />
    <div className="campo"><label htmlFor="conc">Conclusão técnica</label><div className="campo-caixa"><select id="conc" required value={relatorio.conclusaoTecnica} onChange={(e) => onMudar({ conclusaoTecnica: e.target.value })}><option value="">Seleccione uma conclusão</option>{[...new Set([...CONCLUSOES_TECNICAS, ...(relatorio.conclusaoTecnica && !CONCLUSOES_TECNICAS.some((c) => c === relatorio.conclusaoTecnica) ? [relatorio.conclusaoTecnica] : [])])].map((c) => <option key={c} value={c}>{c}</option>)}</select></div></div>
    <div className="inspector-aviso-tecnico"><Icone nome="aviso" /><span><strong>Conclusão técnica, não financeira</strong><small>O relatório não decide nem autoriza qualquer indemnização.</small></span></div>
    <details className="inspector-dados-adicionais"><summary>Data, relato do agricultor e limitações</summary><Campo rotulo="Data da visita" tipo="date" valor={relatorio.dataVisita} onMudar={(v) => onMudar({ dataVisita: v })} /><AreaTexto id="relato" rotulo="Relato do agricultor" valor={relatorio.relatoAgricultor} onMudar={(v) => onMudar({ relatoAgricultor: v })} ajuda="Registe separadamente o que o agricultor relatou." /><AreaTexto id="lim" rotulo="Limitações da visita" valor={relatorio.limitacoes} onMudar={(v) => onMudar({ limitacoes: v })} ajuda="Ex.: parcela inacessível ou visita depois da fase de cultivo." /></details>
    {erro && <p className="erro-texto" role="alert">{erro}</p>}
    <div className="inspector-rascunho-status"><Icone nome="relogio" /> Rascunho guardado neste aparelho.</div>
    <EtapaAccoes onAnterior={onAnterior} onContinuar={onContinuar} texto="Rever complementos" />
  </>
}

function Complementos({ onAnterior, onContinuar }: { onAnterior: () => void; onContinuar: () => void }) {
  return <>
    <div className="inspector-sem-complementos"><span><Icone nome="certo" tamanho={26} /></span><h3>Sem complementos pendentes</h3><p>Quando a NOSSA solicitar informação adicional, verá aqui os pontos e o histórico de versões.</p></div>
    <EtapaAccoes onAnterior={onAnterior} onContinuar={onContinuar} texto="Ir para sincronização" />
  </>
}

function Sincronizacao({ missao, relatorio, online, estado, erro, onAnterior, onSincronizar }: { missao: Missao; relatorio: RelatorioTecnico; online: boolean; estado: 'pronto' | 'a-enviar' | 'erro'; erro: string; onAnterior: () => void; onSincronizar: () => void }) {
  const enviado = missao.estado === 'RelatorioEnviado' && !!missao.relatorio
  return <>
    <div className="inspector-sync-lista">
      <div><span className="feito"><Icone nome="certo" /></span><span><strong>Relatório técnico · {missao.codigo}</strong><small>{enviado ? `Enviado ${missao.relatorio?.enviadoEm ? dataHora(missao.relatorio.enviadoEm) : ''}` : relatorio.observacaoDirecta.trim() ? 'Rascunho pronto para sincronizar' : 'Observação e conclusão necessárias'}</small></span><EstadoBadge tom={enviado ? 'folha' : 'milho'} icone={enviado ? 'certo' : 'relogio'}>{enviado ? 'Concluído' : 'Por enviar'}</EstadoBadge></div>
      <div><span className="feito"><Icone nome="certo" /></span><span><strong>Missão · {missao.codigo}</strong><small>{missao.fazendaNome} · {missao.municipio}</small></span><EstadoBadge tom={missao.estado === 'RelatorioEnviado' ? 'folha' : 'chuva'} icone={missao.estado === 'RelatorioEnviado' ? 'certo' : 'lupa'}>{missao.estado === 'RelatorioEnviado' ? 'Concluída' : 'Em curso'}</EstadoBadge></div>
    </div>
    <p className={`inspector-sync-nota ${online ? 'ligado' : 'desligado'}`}><Icone nome={online ? 'info' : 'aviso'} /> {online ? 'O relatório será enviado à NOSSA. As fotografias desta sessão não são incluídas no envio.' : 'Sem ligação. O relatório permanece guardado neste aparelho até poder sincronizar.'}</p>
    {erro && <p className="erro-texto" role="alert">{erro}</p>}
    <div className="inspector-etapa-accoes"><button type="button" className="botao botao-sec" onClick={onAnterior}><Icone nome="voltar" /> Voltar</button><button type="button" className="botao" onClick={onSincronizar} disabled={!online || estado === 'a-enviar' || enviado}>{enviado ? 'Relatório sincronizado' : estado === 'a-enviar' ? 'A sincronizar…' : estado === 'erro' ? 'Tentar novamente' : 'Sincronizar agora'} <Icone nome="avancar" /></button></div>
  </>
}

function EtapaAccoes({ onAnterior, onContinuar, texto }: { onAnterior?: () => void; onContinuar: () => void; texto: string }) {
  return <div className="inspector-etapa-accoes">{onAnterior ? <button type="button" className="botao botao-sec" onClick={onAnterior}><Icone nome="voltar" /> Voltar</button> : <span />}<button type="button" className="botao" onClick={onContinuar}>{texto} <Icone nome="avancar" /></button></div>
}

function AreaTexto({ id, rotulo, valor, onMudar, ajuda }: { id: string; rotulo: string; valor: string; onMudar: (v: string) => void; ajuda: string }) {
  return <div className="campo"><label htmlFor={id}>{rotulo}</label><div className="campo-caixa"><textarea id={id} rows={3} value={valor} onChange={(e) => onMudar(e.target.value)} aria-describedby={`${id}-a`} /></div><p id={`${id}-a`} className="campo-ajuda">{ajuda}</p></div>
}
