import { useEffect, useRef, useState } from 'react'
import { Link, useParams, useSearchParams } from 'react-router'
import { api, ApiErro } from '../../api'
import type { Missao, RelatorioTecnico } from '../../api/tipos'
import { Conteudo, NaoDisponivel } from '../../componentes/Estados'
import { EstadoBadge } from '../../componentes/EstadoBadge'
import { Icone } from '../../componentes/Icone'
import { Campo } from '../../componentes/Campo'
import { usePedido } from '../../hooks/usePedido'
import { armazenamento } from '../../estado/store'
import { dadosMudaram, mostrarToast } from '../../estado/dados'
import { data, dataHora, hoje } from '../../dominio/formato'
import { useSessao } from '../../estado/sessao'
import { CalculoApolice } from '../nossa/Eventos'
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

const CHECKLIST = [
  ['contacto', 'Contacto com o agricultor confirmado'],
  ['acesso', 'Acesso à lavra confirmado'],
  ['identificacao', 'Colete e identificação preparados'],
  ['telemovel', 'Telemóvel carregado'],
  ['offline', 'Percurso e dados necessários disponíveis offline'],
] as const

function relatorioVazio(): RelatorioTecnico {
  return { dataVisita: hoje(), observacaoDirecta: '', relatoAgricultor: '', limitacoes: '', conclusaoTecnica: '' }
}

function chaveMissao(id: string) { return `cadelabs.inspector.missao.${id}` }

function lerRascunho(id: string): RascunhoMissao {
  const anterior = armazenamento.ler<RelatorioTecnico | null>(`cadelabs.relatorio.${id}`, null)
  return armazenamento.ler<RascunhoMissao>(chaveMissao(id), {
    relatorio: anterior ?? relatorioVazio(), preparacao: {}, chegada: false, visitaIniciada: false, impedimento: '',
  })
}

export function Missoes() {
  const lista = usePedido<Missao[]>((signal) => api.missoes({ signal }), [])
  const sessao = useSessao()
  if (!api.disponivel('missoes')) return <div className="pilha-g"><h1>O meu trabalho</h1><NaoDisponivel funcao="As missões de vistoria" /></div>
  const nome = sessao.nome.replace('[DEMO] ', '').trim().split(/\s+/)[0] || 'Inspector'
  return (
    <div className="pilha-g inspector-dashboard">
      <Conteudo pedido={lista} vazio={(x) => x.length === 0 ? <div className="bloco inspector-vazio"><h2>Sem missões atribuídas</h2><p className="secundario">As vistorias atribuídas pela NOSSA aparecerão aqui.</p></div> : null}>
        {(missoes) => (
          <>
            <section className="inspector-hero">
              <div><p className="dashboard-kicker">BOM DIA, {nome.toLocaleUpperCase('pt-AO')}</p><h2>O seu trabalho está em dia.</h2><p><Icone nome="servidor" tamanho={16} /> Ligação à plataforma · {data(hoje())}</p></div>
              <div className="inspector-data-hoje"><strong>{data(hoje())}</strong><span>HOJE</span></div>
            </section>
            <div className="inspector-metricas">
              <article className="bloco"><span>Missões atribuídas</span><strong>{missoes.length}</strong><small>Total na sua carteira</small></article>
              <article className="bloco"><span>Por iniciar</span><strong>{missoes.filter((m) => m.estado === 'Atribuida').length}</strong><small>Preparação necessária</small></article>
              <article className="bloco"><span>Relatórios enviados</span><strong>{missoes.filter((m) => m.estado === 'RelatorioEnviado').length}</strong><small>Sincronizados com a NOSSA</small></article>
            </div>
            <section className="bloco inspector-tarefas" aria-labelledby="t-tarefas-inspector">
              <header><div><p className="pagina-kicker">AGENDA DE CAMPO</p><h2 id="t-tarefas-inspector">Próximas tarefas</h2></div><span className="secundario">{missoes.length} missões</span></header>
              <ul className="inspector-lista-missoes">{missoes.map((m) => {
                const [tom, icone, estado] = BADGE[m.estado]
                return <li key={m.id}><Link className="inspector-missao-linha" to={`/inspector/missoes/${m.id}`}>
                  <span className="inspector-data-missao"><strong>{data(m.prazo).split(' ')[0]}</strong><small>{m.estado === 'RelatorioEnviado' ? 'OK' : 'PRAZO'}</small></span>
                  <span className="inspector-missao-info"><strong>{m.motivo}</strong><span>{m.fazendaNome} · {m.municipio}, {m.provinciaNome}</span><small>{m.agricultorNome} · Missão {m.codigo}</small></span>
                  <EstadoBadge tom={tom} icone={icone}>{estado}</EstadoBadge><Icone nome="avancar" />
                </Link></li>
              })}</ul>
            </section>
          </>
        )}
      </Conteudo>
    </div>
  )
}

export function MissaoDetalhe() {
  const { id = '' } = useParams()
  const [params, setParams] = useSearchParams()
  const missao = usePedido<Missao | null>((signal) => api.missao(id, { signal }), [id])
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
    if (novos.length !== (files?.length ?? 0)) setErro('Só pode adicionar fotografias neste espaço.')
    setFotografias((actual) => [...actual, ...novos])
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
              <header className="inspector-etapa-cabecalho"><div><p className="pagina-kicker">MISSÃO {k!.codigo}</p><h2>{ETAPAS[indice].nome}</h2><p className="secundario">{k!.fazendaNome} · {k!.municipio}, {k!.provinciaNome}</p></div><EstadoBadge tom={completo ? 'folha' : k!.estado === 'Atribuida' ? 'milho' : 'chuva'} icone={completo ? 'certo' : 'relogio'}>{completo ? 'Sincronizada' : k!.estado === 'Atribuida' ? 'Aguarda visita' : 'Em curso'}</EstadoBadge></header>

              {etapa === 'detalhe' && <DetalheMissao missao={k!} onContinuar={seguinte} />}
              {etapa === 'preparacao' && <Preparacao rascunho={rascunho} onMudar={mudar} onAnterior={anterior} onContinuar={seguinte} />}
              {etapa === 'visita' && <Visita missao={k!} rascunho={rascunho} onMudar={mudar} onMudarRelatorio={mudarRelatorio} onAnterior={anterior} onContinuar={seguinte} />}
              {etapa === 'evidencias' && <Evidencias fotografias={fotografias} urlFoto={urlFoto} onAnexar={anexar} onRemover={removerFoto} observacao={rascunho.relatorio.observacaoDirecta} onMudarObservacao={(v) => mudarRelatorio({ observacaoDirecta: v })} erro={erro} onAnterior={anterior} onContinuar={seguinte} />}
              {etapa === 'relatorio' && <Relatorio relatorio={relatorio} servidor={!!relatorioServidor} onMudar={mudarRelatorio} erro={erro} onAnterior={anterior} onContinuar={seguinte} />}
              {etapa === 'complementos' && <Complementos fotografiaCount={fotografias.length} rascunho={rascunho} onAnterior={anterior} onContinuar={seguinte} />}
              {etapa === 'sincronizacao' && <Sincronizacao missao={k!} relatorio={relatorio} online={online} estado={estadoSync} erro={erro} onAnterior={anterior} onSincronizar={() => sincronizar(k!)} />}
            </section>
            {etapa === 'detalhe' && <details className="bloco inspector-apolice"><summary>Ver dados da apólice e cálculo</summary><CalculoApolice id={k!.apoliceId} semLigacoes /></details>}
          </div>
          <aside className="bloco inspector-progresso" aria-label="Progresso da missão">
            <p className="pagina-kicker">PROGRESSO DA MISSÃO</p>
            <ol>{ETAPAS.map((item, i) => <li key={item.id} className={i < progresso ? 'feito' : i === indice ? 'actual' : ''}><button type="button" onClick={() => irPara(item.id)} aria-current={i === indice ? 'step' : undefined}><span className="inspector-passo-icone"><Icone nome={i < progresso ? 'certo' : i === 0 ? 'lista' : 'relogio'} tamanho={16} /></span><span><strong>{item.nome}</strong><small>{i < progresso ? 'Concluído' : i === indice ? 'Etapa actual' : 'Por fazer'}</small></span></button></li>)}</ol>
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
    <div className="inspector-checklist">{CHECKLIST.map(([id, texto]) => <label key={id} className="inspector-check-item"><input type="checkbox" checked={!!rascunho.preparacao[id]} onChange={(e) => marcar(id, e.target.checked)} /><span className="inspector-check-icone"><Icone nome={rascunho.preparacao[id] ? 'certo' : 'relogio'} /></span><span><strong>{texto}</strong><small>{rascunho.preparacao[id] ? 'Confirmado' : 'Por confirmar'}</small></span></label>)}</div>
    <EtapaAccoes onAnterior={onAnterior} onContinuar={onContinuar} texto="Iniciar visita" />
  </>
}

function Visita({ missao, rascunho, onMudar, onMudarRelatorio, onAnterior, onContinuar }: { missao: Missao; rascunho: RascunhoMissao; onMudar: (p: Partial<RascunhoMissao>) => void; onMudarRelatorio: (p: Partial<RelatorioTecnico>) => void; onAnterior: () => void; onContinuar: () => void }) {
  return <>
    <div className="inspector-mapa-esquematico inspector-mapa-compacto" role="img" aria-label={`Mapa esquemático da zona de visita em ${missao.municipio}, ${missao.provinciaNome}`}><span className="inspector-caminho" /><i className="zona zona-a" /><i className="zona zona-b" /><i className="zona zona-c" /><span className="inspector-marcador"><Icone nome="localizacao" tamanho={19} /></span></div>
    <p className="inspector-localizacao-disponivel"><Icone nome="certo" /> Zona da missão: {missao.municipio}, {missao.provinciaNome}. Registe a chegada manualmente quando estiver no local.</p>
    <div className="inspector-opcoes-visita">
      <button type="button" className={rascunho.visitaIniciada ? 'seleccionado' : ''} onClick={() => onMudar({ visitaIniciada: true })}><Icone nome="relogio" /><strong>Iniciar visita</strong><span>{rascunho.visitaIniciada ? 'Visita iniciada' : 'Registar início no terreno'}</span></button>
      <button type="button" className={rascunho.chegada ? 'seleccionado' : ''} onClick={() => onMudar({ chegada: !rascunho.chegada })}><Icone nome="localizacao" /><strong>{rascunho.chegada ? 'Chegada registada' : 'Registar chegada'}</strong><span>{rascunho.chegada ? 'Registado neste aparelho' : 'Registar chegada neste aparelho'}</span></button>
    </div>
    <Campo rotulo="Data da visita" tipo="date" valor={rascunho.relatorio.dataVisita} onMudar={(v) => onMudarRelatorio({ dataVisita: v })} />
    <AreaTexto id="impedimento" rotulo="Impedimento (se houver)" valor={rascunho.impedimento} onMudar={(v) => { onMudar({ impedimento: v }); onMudarRelatorio({ limitacoes: v }) }} ajuda="Registe se não conseguiu aceder à parcela ou concluir a visita. Esta nota também segue nas limitações do relatório." />
    <EtapaAccoes onAnterior={onAnterior} onContinuar={onContinuar} texto="Registar evidências" />
  </>
}

function Evidencias({ fotografias, urlFoto, onAnexar, onRemover, observacao, onMudarObservacao, erro, onAnterior, onContinuar }: { fotografias: File[]; urlFoto: (file: File) => string; onAnexar: (files: FileList | null) => void; onRemover: (file: File) => void; observacao: string; onMudarObservacao: (v: string) => void; erro: string; onAnterior: () => void; onContinuar: () => void }) {
  return <>
    <p className="inspector-intro">Fotografias e observações recolhidas no terreno.</p>
    <label className="inspector-upload"><input type="file" accept="image/*" multiple onChange={(e) => onAnexar(e.target.files)} /><span className="inspector-upload-icone"><Icone nome="mais" tamanho={22} /></span><strong>Adicionar fotografias</strong><small>Escolha imagens deste aparelho. Os anexos ficam locais e não seguem no relatório.</small></label>
    {erro && <p className="erro-texto" role="alert">{erro}</p>}
    {fotografias.length > 0 ? <div className="inspector-fotos">{fotografias.map((f) => <figure key={`${f.name}-${f.lastModified}`}><img src={urlFoto(f)} alt={`Evidência: ${f.name}`} /><figcaption>{f.name}<button type="button" className="botao-texto" onClick={() => onRemover(f)}>Remover</button></figcaption></figure>)}</div> : <p className="inspector-sem-fotos"><Icone nome="documento" /> Ainda não foram adicionadas fotografias.</p>}
    <AreaTexto id="observacao-campo" rotulo="Observação de campo" valor={observacao} onMudar={onMudarObservacao} ajuda="Descreva o que vê na parcela; esta observação também fica no relatório técnico." />
    <EtapaAccoes onAnterior={onAnterior} onContinuar={onContinuar} texto="Preparar relatório" />
  </>
}

function Relatorio({ relatorio, servidor, onMudar, erro, onAnterior, onContinuar }: { relatorio: RelatorioTecnico; servidor: boolean; onMudar: (p: Partial<RelatorioTecnico>) => void; erro: string; onAnterior: () => void; onContinuar: () => void }) {
  if (servidor) return <section className="inspector-relatorio-enviado" role="status"><EstadoBadge tom="folha" icone="certo">Relatório sincronizado</EstadoBadge><dl className="inspector-relatorio-dl"><div><dt>Data da visita</dt><dd>{data(relatorio.dataVisita)}</dd></div><div><dt>Observação directa</dt><dd>{relatorio.observacaoDirecta}</dd></div><div><dt>Relato do agricultor</dt><dd>{relatorio.relatoAgricultor || '—'}</dd></div><div><dt>Limitações</dt><dd>{relatorio.limitacoes || '—'}</dd></div><div><dt>Conclusão técnica</dt><dd>{relatorio.conclusaoTecnica}</dd></div></dl><EtapaAccoes onAnterior={onAnterior} onContinuar={onContinuar} texto="Ver complementos" /></section>
  return <>
    <p className="inspector-intro">Separe o que observou daquilo que o agricultor relatou.</p>
    <Campo rotulo="Data da visita" tipo="date" valor={relatorio.dataVisita} onMudar={(v) => onMudar({ dataVisita: v })} />
    <AreaTexto id="obs" rotulo="Observação directa (o que viu)" valor={relatorio.observacaoDirecta} onMudar={(v) => onMudar({ observacaoDirecta: v })} ajuda="Estado da cultura, humidade do solo e sinais de stress observados no terreno." />
    <AreaTexto id="relato" rotulo="Relato do agricultor (o que lhe disseram)" valor={relatorio.relatoAgricultor} onMudar={(v) => onMudar({ relatoAgricultor: v })} ajuda="Mantenha separado da sua observação técnica." />
    <AreaTexto id="lim" rotulo="Limitações da visita" valor={relatorio.limitacoes} onMudar={(v) => onMudar({ limitacoes: v })} ajuda="Ex.: parte da parcela inacessível ou visita depois da fase de cultivo." />
    <AreaTexto id="conc" rotulo="Conclusão técnica" valor={relatorio.conclusaoTecnica} onMudar={(v) => onMudar({ conclusaoTecnica: v })} ajuda="A decisão de indemnização continua a ser da NOSSA." />
    {erro && <p className="erro-texto" role="alert">{erro}</p>}
    <div className="inspector-rascunho-status"><Icone nome="relogio" /> Rascunho guardado neste aparelho.</div>
    <EtapaAccoes onAnterior={onAnterior} onContinuar={onContinuar} texto="Rever complementos" />
  </>
}

function Complementos({ fotografiaCount, rascunho, onAnterior, onContinuar }: { fotografiaCount: number; rascunho: RascunhoMissao; onAnterior: () => void; onContinuar: () => void }) {
  return <>
    <div className="inspector-sem-complementos"><span><Icone nome="certo" tamanho={26} /></span><h3>Sem complementos pendentes</h3><p>A missão não tem um complemento adicional registado. Se precisar de acrescentar contexto, use as limitações ou a conclusão do relatório.</p></div>
    <section className="inspector-resumo-complementos"><h3>Antes de sincronizar</h3><p><Icone nome={rascunho.chegada ? 'certo' : 'relogio'} /> Chegada {rascunho.chegada ? 'registada' : 'não registada'}</p><p><Icone nome="documento" /> {fotografiaCount} {fotografiaCount === 1 ? 'fotografia nesta sessão' : 'fotografias nesta sessão'}</p><p><Icone nome={rascunho.relatorio.observacaoDirecta.trim() ? 'certo' : 'relogio'} /> Observação {rascunho.relatorio.observacaoDirecta.trim() ? 'preenchida' : 'por preencher'}</p></section>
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
