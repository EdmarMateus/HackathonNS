/** I02–I07: os seis passos da missão. Cada escrita passa pela fila offline; as leituras têm cópia local. */
import { useEffect, useRef, useState, type ReactNode } from 'react'
import { Link, Navigate, useLocation, useNavigate, useParams } from 'react-router'
import { campo } from '../../api/servicos'
import type { MissaoResponse, RelatorioMissaoV2Response, TipoImpedimento } from '../../api/openapi-tipos'
import { comCopia } from '../../campo/copiaLocal'
import { ETAPAS, etapaActual, etapasDaMissao, ITENS_PREPARACAO, missaoActiva as activa, podeAbrir, preparacaoCompleta, type Etapa, type SlugEtapa } from '../../campo/etapas'
import { filaCampo, LIMITES_CAMPO, reduzirFotografia, validarEvidencia, type ItemFila, type OperacaoCampo } from '../../campo/fila'
import { novaChaveIdempotencia } from '../../api/idempotencia'
import { DialogoConfirmar } from '../../componentes/Dialogo'
import { Carregando, Conteudo, Erro } from '../../componentes/Estados'
import { Icone } from '../../componentes/Icone'
import { dadosMudaram } from '../../estado/dados'
import { etapasStore } from '../../estado/etapas'
import { usePedido } from '../../hooks/usePedido'
import { data, dataHora, Etiqueta, mensagemDeErro, numero } from '../kit'
import { CabecaMissao, FotoLocal, FotoServidor, lembrarMissao, MapaMissao, operacoesValidas, Progresso, registar, rotaMissao, Selo, ultimaMissao, useFila } from './comum'

export function Missao() {
  const { id = '', passo = 'detalhe' } = useParams()
  if (passo === 'sincronizacao') return <Navigate to="/inspector/sincronizacao" replace />
  if (id === 'actual') return <Navigate to="/inspector/missoes" replace />
  return <MissaoAberta key={id} id={id} passo={passo === 'continuar' ? null : ETAPAS.find((e) => e.slug === passo)?.slug ?? 'detalhe'} />
}

type Rascunho = { faseCultura: string; extensaoDanosPct: string; causaProvavel: string; observacoes: string; recomendacao: string; dadosConfirmados: boolean | null }
const VAZIO: Rascunho = { faseCultura: '', extensaoDanosPct: '', causaProvavel: '', observacoes: '', recomendacao: '', dadosConfirmados: null }
type Origem = { faseCultura?: string | null; extensaoDanosPct?: number | null; causaProvavel?: string | null; observacoes?: string | null; recomendacao?: string | null; dadosConfirmados?: boolean | null }
const paraRascunho = (r: Origem): Rascunho => ({ faseCultura: r.faseCultura ?? '', extensaoDanosPct: r.extensaoDanosPct == null ? '' : String(r.extensaoDanosPct), causaProvavel: r.causaProvavel ?? '', observacoes: r.observacoes ?? '', recomendacao: r.recomendacao ?? '', dadosConfirmados: r.dadosConfirmados ?? null })
const percentagem = (t: string) => (t.trim() === '' ? null : Number(t.replace(',', '.')))
const paraCorpo = (r: Rascunho) => ({ faseCultura: r.faseCultura.trim() || null, extensaoDanosPct: percentagem(r.extensaoDanosPct), causaProvavel: r.causaProvavel || null, observacoes: r.observacoes.trim() || null, recomendacao: r.recomendacao.trim() || null, dadosConfirmados: r.dadosConfirmados })

type Aviso = { texto: string; erro?: boolean }
/** Faz a operação e diz se foi aceite (enviada ou guardada na fila). */
type Fazer = (op: OperacaoCampo, sucesso: string) => Promise<boolean>
type PassoProps = {
  x: MissaoResponse; fila: ItemFila[]; fazer: Fazer; ocupado: boolean; etapa: Etapa
  /** Etapa concluída e por rectificar: só se consulta. */
  leitura: boolean
  fecharRectificacao: () => void
  /** Vai já para uma etapa aberta. */
  ir: (slug: SlugEtapa) => void
  /** Vai para a etapa seguinte assim que esta ficar concluída. */
  avancar: (slug: SlugEtapa) => void
  avisar: (a: Aviso | null) => void
}

/**
 * Operações aceites pelo servidor que a missão lida ainda não mostra. Sem isto, entre o envio e a nova leitura a etapa
 * voltava a parecer por fazer e o inspector era mandado para trás.
 */
function useAceites(id: string, dados?: MissaoResponse) {
  const [aceites, setAceites] = useState<{ item: ItemFila; antes?: MissaoResponse }[]>([])
  const lidos = useRef(dados)
  useEffect(() => { lidos.current = dados }, [dados])
  useEffect(() => filaCampo.ouvirEnvios((item) => { if (item.missaoId === id) setAceites((l) => [...l.filter((a) => a.antes === lidos.current), { item, antes: lidos.current }]) }), [id])
  return aceites.filter((a) => a.antes === dados).map((a) => a.item)
}

function MissaoAberta({ id, passo }: { id: string; passo: SlugEtapa | null }) {
  const navegar = useNavigate()
  const bloqueada = (useLocation().state as { bloqueada?: string } | null)?.bloqueada
  const m = usePedido((s) => comCopia(`missao-${id}`, () => campo.missao(id, { signal: s })), [id])
  const rel = usePedido((s) => comCopia(`relatorio-${id}`, () => campo.relatorio(id, { signal: s })), [id])
  const fila = useFila().filter((i) => i.missaoId === id)
  const [aviso, setAviso] = useState<Aviso | null>(null)
  // Enquanto o servidor não responde, a operação em curso ainda não conta para as etapas.
  const [inicio, setInicio] = useState<string | null>(null)
  const ocupado = inicio !== null
  const [destino, setDestino] = useState<SlugEtapa | null>(null)
  const [rectificar, setRectificar] = useState(false)
  const aceites = useAceites(id, m.dados)
  // O texto vive aqui para não se perder ao mudar de passo; nunca é substituído por cima do que o inspector já escreveu.
  const [escrito, setEscrito] = useState<Rascunho | null>(null)
  const [gravado, setGravado] = useState<Rascunho | null>(null)
  const naFila = fila.findLast((i) => i.tipo === 'gravarRelatorio')
  const guardado = naFila?.tipo === 'gravarRelatorio' ? naFila.corpo : rel.dados?.rascunho ?? rel.dados?.versoes?.at(-1)
  const texto = escrito ?? (guardado ? paraRascunho(guardado) : VAZIO)

  useEffect(() => { if (m.dados) lembrarMissao(id) }, [id, m.dados])
  useEffect(() => { if (m.erro && !m.dados && ultimaMissao() === id) lembrarMissao(null) }, [id, m.erro, m.dados])
  useEffect(() => { setAviso(null); setRectificar(false); setDestino(null) }, [passo])

  const naoRepetidas = operacoesValidas(fila, id).filter((i) => (!inicio || i.criadaEm < inicio) && !aceites.some((a) => a.id === i.id))
  const etapas = m.dados ? etapasDaMissao(m.dados, [...aceites, ...naoRepetidas].sort((a, b) => a.criadaEm.localeCompare(b.criadaEm))) : []
  const fechadas = etapas.filter((e) => !podeAbrir(e)).map((e) => e.slug).join()
  useEffect(() => { etapasStore.set({ missaoId: id, fechadas: fechadas ? fechadas.split(',') : [] }) }, [id, fechadas])
  const chegou = !ocupado && !!destino && etapas.some((e) => e.slug === destino && podeAbrir(e))
  useEffect(() => { if (chegou) void navegar(rotaMissao(id, destino!)) }, [chegou, destino, id, navegar])

  const fazer: Fazer = async (op, sucesso) => {
    setAviso(null); setDestino(null); setInicio(new Date().toISOString())
    try {
      const r = await registar(id, op)
      if (r.estado === 'rejeitada') { setAviso({ texto: r.erro ?? 'O servidor recusou o pedido.', erro: true }); return false }
      setAviso({ texto: r.estado === 'enviada' ? sucesso : 'Guardado neste dispositivo. Será enviado quando houver ligação.' })
      return true
    } catch (e) { setAviso({ texto: mensagemDeErro(e), erro: true }); return false } finally { setInicio(null) }
  }
  const gravar = async () => {
    const ok = await fazer({ tipo: 'gravarRelatorio', corpo: paraCorpo(texto) }, 'Rascunho guardado.')
    if (ok) setGravado(escrito)
    return ok
  }
  const ir = (slug: SlugEtapa) => { void navegar(rotaMissao(id, slug)) }

  if (m.erro && !m.dados) return <Erro mensagem={m.erro} onRepetir={m.recarregar} />
  if (!m.dados) return <Carregando />
  const x = m.dados
  if (passo === null) return <Navigate to={rotaMissao(id, etapaActual(etapas).slug)} replace />
  const etapa = etapas.find((e) => e.slug === passo)!
  if (!podeAbrir(etapa)) return <Navigate to={rotaMissao(id, etapaActual(etapas).slug)} state={{ bloqueada: etapa.nome }} replace />
  // Um complemento pedido já é uma rectificação: o relatório abre pronto a corrigir.
  const leitura = etapa.estado === 'concluida' && !rectificar && !(passo === 'relatorio' && etapa.rectificavel)
  const comum: PassoProps = { x, fila, fazer, ocupado, etapa, leitura, fecharRectificacao: () => setRectificar(false), ir, avancar: setDestino, avisar: setAviso }
  const doTexto = { ...comum, texto, escrever: (r: Partial<Rascunho>) => setEscrito({ ...texto, ...r }), sujo: escrito !== gravado, gravar, editavel: editavel(x, fila) && !leitura }
  return <div className="inspector-missao">
    <section className="bloco inspector-cartao">
      <Link className="inspector-trocar" to="/inspector/missoes"><Icone nome="lista" tamanho={16} /> Trocar de missão</Link>
      <CabecaMissao titulo={etapa.nome} missao={x} porEnviar={fila.length} />
      {x.estado === 'Cancelada' && <Nota titulo="Missão cancelada">{x.motivoCancelamento ?? 'A NOSSA cancelou esta missão.'}</Nota>}
      {x.impedimento && <Nota titulo={`Visita impedida: ${x.impedimento.tipoNome}`}>{x.impedimento.descricao} · {dataHora(x.impedimento.em)}.{!x.estadoVisita && ' Proponha outra data ao agricultor.'}</Nota>}
      {bloqueada && !aviso && <Nota titulo={`Etapa bloqueada: ${bloqueada}`}>Conclua primeiro: {etapaActual(etapas).nome}.</Nota>}
      {etapa.estado === 'concluida' && <div className="inspector-concluida" role="status"><Icone nome={leitura ? 'certo' : 'documento'} tamanho={20} />
        <span><strong>{leitura ? 'Etapa concluída' : 'A rectificar'}</strong><small>{leitura ? etapa.rectificavel ? 'Não precisa de a repetir. Se houver um erro, rectifique-a.' : 'Só para consulta.' : 'O que guardar substitui o registo anterior.'}</small></span>
        {passo !== 'relatorio' && etapa.rectificavel && <button type="button" className="botao botao-sec" disabled={ocupado} onClick={() => setRectificar(!rectificar)}>{rectificar ? 'Cancelar' : 'Rectificar'}</button>}</div>}
      {aviso && <p role={aviso.erro ? 'alert' : 'status'} className={`estado ${aviso.erro ? 'estado-erro' : ''}`}>{aviso.texto}</p>}
      {passo === 'detalhe' && <Detalhe {...comum} />}
      {passo === 'preparacao' && <Preparacao {...comum} />}
      {passo === 'visita' && <Visita {...comum} />}
      {passo === 'evidencias' && <Evidencias {...doTexto} />}
      {passo === 'relatorio' && <Relatorio {...doTexto} dados={rel.dados} />}
      {passo === 'complementos' && <Complementos {...comum} />}
    </section>
    <Progresso missaoId={id} etapas={etapas} actual={passo} />
  </div>
}

/** O relatório e as fotografias mudam até ao envio, e de novo quando a NOSSA pede complemento. */
const editavel = (x: MissaoResponse, fila: ItemFila[]) => !fila.some((i) => i.tipo === 'enviarRelatorio')
  && (activa(x) ? x.estadoRelatorio !== 'Enviado' : x.estado === 'Concluida' && x.estadoRelatorio === 'ComplementoPedido')

function Nota({ titulo, children }: { titulo: string; children: ReactNode }) {
  return <p className="inspector-nota" role="note"><Icone nome="info" tamanho={20} /><span><strong>{titulo}</strong><small>{children}</small></span></p>
}

function Rodape({ onVoltar, children }: { onVoltar: () => void; children: ReactNode }) {
  return <footer className="inspector-rodape"><button type="button" className="botao botao-sec" onClick={onVoltar}><Icone nome="voltar" /> Voltar</button><div>{children}</div></footer>
}

const agoraLocal = () => { const d = new Date(); return new Date(d.getTime() - d.getTimezoneOffset() * 60000).toISOString().slice(0, 16) }

function Detalhe({ x, fazer, ocupado, ir, fila, etapa, leitura, fecharRectificacao }: PassoProps) {
  const navegar = useNavigate()
  const [contacto, setContacto] = useState('')
  const [marcar, setMarcar] = useState(false)
  const [quando, setQuando] = useState('')
  const [nota, setNota] = useState('')
  const porMarcar = !x.estadoVisita || x.estadoVisita === 'Recusada'
  const porEnviar = fila.some((i) => i.tipo === 'proporVisita')
  const propor = async (iso: string, sucesso: string) => {
    if (await fazer({ tipo: 'proporVisita', corpo: { data: iso, motivo: nota.trim() || null } }, sucesso)) { setMarcar(false); setQuando(''); setNota(''); fecharRectificacao() }
  }
  async function verContacto() {
    try { const c = await campo.contacto(x.id!); setContacto(`${c.agricultorNome} · ${c.telefone ?? 'sem telefone registado'}`) } catch (e) { setContacto(mensagemDeErro(e)) }
  }
  return <>
    <MapaMissao missao={x} />
    <ul className="inspector-linhas">
      <li><Icone nome="prancheta" /><div><strong>Objectivo da visita</strong><small>{x.objectivo ?? (x.propostaId ? 'Validar presencialmente a proposta de seguro' : x.tipo === 'VerificacaoDeEvento' ? 'Verificar o evento reportado' : 'Vistoria da parcela')}</small>{x.instrucoes && <small>{x.instrucoes}</small>}</div></li>
      <li><Icone nome="planta" /><div><strong>Parcela</strong><small>{[x.parcela?.cultura, `${numero(x.parcela?.areaHectares ?? 0)} ha`, x.parcela?.localizacao?.municipio, x.parcela?.localizacao?.provinciaNome].filter(Boolean).join(' · ')}</small></div></li>
      <li><Icone nome="telefone" /><div><strong>Contacto autorizado</strong><small>{contacto || 'Só para combinar a visita. A consulta fica registada.'}</small></div>{activa(x) && !contacto && <button type="button" className="botao-texto" onClick={() => void verContacto()}>Ver contacto</button>}</li>
      <li><Icone nome="calendario" /><div><strong>Data da visita</strong>
        <small>{x.dataProposta ? dataHora(x.dataProposta) : `Por marcar, até ${data(x.dataLimite)}`}{x.estadoVisita === 'Recusada' && x.motivoVisita ? ` · Motivo: ${x.motivoVisita}` : ''}</small>
        {x.estadoVisita === 'Reagendada' && <small>O agricultor pediu esta data.</small>}</div>
        {porEnviar ? <Selo tom="milho">Por enviar</Selo> : x.estadoVisita ? <Etiqueta estado={x.estadoVisita} nome={x.estadoVisita === 'Proposta' ? 'Por confirmar' : undefined} /> : null}
      </li>
    </ul>
    {activa(x) && !leitura && <div className="inspector-marcar">
      {x.estadoVisita === 'Reagendada' && <button type="button" className="botao" disabled={ocupado} onClick={() => void propor(x.dataProposta!, 'Visita confirmada. O agricultor foi avisado.')}>Aceitar a data pedida</button>}
      {porMarcar || marcar || etapa.estado === 'concluida' ? <form className="inspector-form" onSubmit={(e) => { e.preventDefault(); void propor(new Date(quando).toISOString(), 'Data proposta. O agricultor vai confirmar.') }}>
        <label className="campo"><span>Data e hora</span><input type="datetime-local" required value={quando} min={agoraLocal()} max={`${x.dataLimite}T23:59`} onChange={(e) => setQuando(e.target.value)} /></label>
        <label className="campo"><span>Nota para o agricultor (opcional)</span><input maxLength={500} value={nota} onChange={(e) => setNota(e.target.value)} /></label>
        {etapa.estado === 'concluida' && <p className="secundario pequeno">O agricultor tem de confirmar a nova data. Até lá, as etapas seguintes ficam bloqueadas; o que já registou mantém-se.</p>}
        <button className="botao" disabled={ocupado || !quando}>{etapa.estado === 'concluida' ? 'Propor nova data' : 'Propor visita'}</button>
      </form> : <button type="button" className="botao botao-sec" onClick={() => setMarcar(true)}>Propor outra data</button>}
    </div>}
    {activa(x) && etapa.estado !== 'concluida' && <p className="secundario pequeno">{x.estadoVisita === 'Proposta' ? 'A preparação abre quando o agricultor confirmar a data.' : 'A preparação abre quando houver uma data confirmada com o agricultor.'}</p>}
    <Rodape onVoltar={() => void navegar('/inspector/missoes')}>{activa(x) && etapa.estado !== 'concluida' && <button type="button" className="botao botao-sec" onClick={dadosMudaram}><Icone nome="actualizar" /> Actualizar</button>}
      <button type="button" className="botao" disabled={etapa.estado !== 'concluida'} onClick={() => ir('preparacao')}>Continuar <Icone nome="avancar" /></button></Rodape>
  </>
}

function Preparacao({ x, fila, fazer, ocupado, ir, avancar, etapa, leitura, fecharRectificacao }: PassoProps) {
  const naFila = fila.findLast((i) => i.tipo === 'preparacao')
  const guardada = naFila?.tipo === 'preparacao' ? naFila.corpo : x.preparacao
  const [mudou, setMudou] = useState<{ checklist: string[]; notas: string } | null>(null)
  const { checklist, notas } = (leitura ? null : mudou) ?? { checklist: guardada?.checklist ?? [], notas: guardada?.notas ?? '' }
  const itens = [...ITENS_PREPARACAO, ...checklist.filter((c) => !ITENS_PREPARACAO.includes(c))]
  const faltam = ITENS_PREPARACAO.filter((c) => !checklist.includes(c)).length
  const guardar = () => fazer({ tipo: 'preparacao', corpo: { checklist, notas: notas.trim() || null } }, 'Preparação guardada.')
  const continuar = async () => {
    if (leitura || (!mudou && etapa.estado === 'concluida')) { ir('visita'); return }
    if (await guardar()) { fecharRectificacao(); avancar('visita') }
  }
  return <>
    <ul className="inspector-checklist">{itens.map((c) => <li key={c}><label>
      <input type="checkbox" disabled={leitura || !activa(x)} checked={checklist.includes(c)} onChange={(e) => setMudou({ notas, checklist: e.target.checked ? [...checklist, c] : checklist.filter((v) => v !== c) })} />
      <strong>{c}</strong><small>{checklist.includes(c) ? 'Concluído' : 'Por preparar'}</small>
    </label></li>)}</ul>
    <label className="campo"><span>Notas</span><textarea rows={2} maxLength={2000} disabled={leitura || !activa(x)} value={notas} onChange={(e) => setMudou({ checklist, notas: e.target.value })} /></label>
    {x.preparadaEm && <p className="secundario pequeno">Guardada em {dataHora(x.preparadaEm)}.</p>}
    {!leitura && faltam > 0 && <p className="secundario pequeno">Para avançar, confirme os {ITENS_PREPARACAO.length} pontos. {faltam === 1 ? 'Falta 1.' : `Faltam ${faltam}.`}</p>}
    <Rodape onVoltar={() => ir('detalhe')}>{!leitura && mudou && !preparacaoCompleta(checklist) && etapa.estado !== 'concluida' && <button type="button" className="botao botao-sec" disabled={ocupado} onClick={() => void guardar()}>Guardar o que está feito</button>}
      <button type="button" className="botao" disabled={ocupado || (!leitura && faltam > 0)} onClick={() => void continuar()}>Continuar <Icone nome="avancar" /></button></Rodape>
  </>
}

const IMPEDIMENTOS: [TipoImpedimento, string][] = [['Ausencia', 'Agricultor ausente'], ['Acesso', 'Sem acesso ao local'], ['Seguranca', 'Condições de segurança'], ['Outro', 'Outro motivo']]

function Visita({ x, fila, fazer, ocupado, ir, avancar, avisar, etapa, leitura, fecharRectificacao }: PassoProps) {
  const [semGps, setSemGps] = useState(false)
  const [aLocalizar, setALocalizar] = useState(false)
  const [aberto, setAberto] = useState(false)
  const [tipo, setTipo] = useState<TipoImpedimento>('Ausencia')
  const [descricao, setDescricao] = useState('')
  const chegadaPorEnviar = fila.some((i) => i.tipo === 'checkIn')
  const feita = etapa.estado === 'concluida'
  const podeRegistar = activa(x) && !leitura
  // Validar uma proposta exige a chegada; uma verificação pode começar sem GPS.
  const podeSemGps = podeRegistar && semGps && !x.propostaId && x.estado === 'Atribuida' && !feita
  const ajudaGps = x.propostaId ? 'Autorize o GPS e tente de novo: os dados da proposta validam-se no local.' : 'Autorize o GPS e tente de novo, ou inicie sem localização e descreva o local no relatório.'
  function chegada() {
    avisar(null)
    if (!navigator.geolocation) { setSemGps(true); avisar({ texto: `Este dispositivo não dá a localização. ${ajudaGps}`, erro: true }); return }
    setALocalizar(true)
    navigator.geolocation.getCurrentPosition(
      (p) => { setALocalizar(false); void fazer({ tipo: 'checkIn', corpo: { latitude: p.coords.latitude, longitude: p.coords.longitude, precisaoM: p.coords.accuracy } }, feita ? 'Chegada rectificada.' : 'Chegada registada.').then((ok) => { if (ok) fecharRectificacao() }) },
      () => { setALocalizar(false); setSemGps(true); avisar({ texto: `Não foi possível obter a localização. ${ajudaGps}`, erro: true }) }, { enableHighAccuracy: true, timeout: 20000 })
  }
  const c = x.checkIn
  return <>
    <MapaMissao missao={x} />
    <div className="inspector-chegada">
      <span className="inspector-quadro folha"><Icone nome="navegar" /></span>
      <div><strong>{c ? 'Chegada registada' : chegadaPorEnviar ? 'Chegada por enviar' : feita && activa(x) ? 'Visita iniciada sem localização' : 'Localização da chegada'}</strong>
        <small>{c ? [dataHora(c.em), c.distanciaM != null && `a ${numero(c.distanciaM)} m da fazenda`, c.precisaoM != null && `precisão de ${numero(Math.round(c.precisaoM))} metros`].filter(Boolean).join(' · ') : activa(x) ? 'Pedida ao telemóvel quando registar a chegada' : 'Sem registo de chegada'}</small>
        {c?.aviso && <small className="erro-texto">{c.aviso}</small>}</div>
      {podeRegistar && <button type="button" className="botao" disabled={ocupado || aLocalizar} onClick={chegada}>{aLocalizar ? 'A localizar…' : c || chegadaPorEnviar ? 'Corrigir a chegada' : 'Registar chegada'}</button>}
    </div>
    {podeRegistar && <div className={podeSemGps ? 'inspector-opcoes' : 'inspector-opcoes inspector-opcoes-uma'}>
      {podeSemGps && <button type="button" disabled={ocupado} onClick={() => void fazer({ tipo: 'iniciar' }, 'Visita iniciada sem localização.')}><Icone nome="certo" tamanho={24} /><strong>Iniciar sem localização</strong><small>Só se o telemóvel não conseguir dar a posição</small></button>}
      <button type="button" aria-expanded={aberto} onClick={() => setAberto(!aberto)}><Icone nome="info" tamanho={24} /><strong>{feita ? 'A visita não se fez afinal' : 'Registar impedimento'}</strong><small>Ausência, acesso ou segurança</small></button>
    </div>}
    {aberto && podeRegistar && <form className="inspector-form" onSubmit={(e) => {
      e.preventDefault()
      void fazer({ tipo: 'impedimento', corpo: { tipo, descricao: descricao.trim() } }, 'Impedimento registado. A NOSSA e o agricultor foram avisados.').then((ok) => { if (ok) { setAberto(false); setDescricao(''); fecharRectificacao(); avancar('detalhe') } })
    }}>
      <label className="campo"><span>Motivo</span><select value={tipo} onChange={(e) => setTipo(e.target.value as TipoImpedimento)}>{IMPEDIMENTOS.map(([v, n]) => <option key={v} value={v}>{n}</option>)}</select></label>
      <label className="campo"><span>O que aconteceu</span><textarea rows={3} required minLength={5} maxLength={1000} value={descricao} onChange={(e) => setDescricao(e.target.value)} /></label>
      <p className="secundario pequeno">A data marcada é anulada e volta à primeira etapa para propor outra. A preparação e as fotografias mantêm-se.</p>
      <button className="botao" disabled={ocupado || descricao.trim().length < 5}>Registar impedimento</button>
    </form>}
    {activa(x) && !feita && <p className="secundario pequeno">As evidências abrem depois de registar a chegada à fazenda.</p>}
    <Rodape onVoltar={() => ir('preparacao')}><button type="button" className="botao" disabled={ocupado || !feita} onClick={() => ir('evidencias')}>Continuar <Icone nome="avancar" /></button></Rodape>
  </>
}

type TextoProps = PassoProps & { texto: Rascunho; escrever: (r: Partial<Rascunho>) => void; sujo: boolean; gravar: () => Promise<boolean>; editavel: boolean }

function Evidencias({ x, fila, fazer, ocupado, ir, avancar, avisar, etapa, leitura, fecharRectificacao, texto, escrever, sujo, gravar, editavel: aberto }: TextoProps) {
  const ev = usePedido((s) => comCopia(`evidencias-${x.id}`, () => campo.evidencias(x.id!, { signal: s })), [x.id])
  const [legenda, setLegenda] = useState('')
  const pendentes = fila.filter((i) => i.tipo === 'evidencia')
  const total = (ev.dados?.length ?? 0) + pendentes.length
  async function juntar(lista: File[]) {
    let n = total
    for (const f of lista) {
      const ficheiro = await reduzirFotografia(f)
      const problema = validarEvidencia(ficheiro, n)
      if (problema) { avisar({ texto: `${f.name}: ${problema}`, erro: true }); return }
      if (!(await fazer({ tipo: 'evidencia', ficheiro, nome: f.name, legenda: legenda.trim() || undefined, capturadoEm: new Date(f.lastModified).toISOString() }, 'Fotografia guardada.'))) return
      n++
    }
    setLegenda('')
  }
  async function remover(anexoId: string) {
    try { await campo.apagarEvidencia(x.id!, anexoId, novaChaveIdempotencia('apagar')); avisar({ texto: 'Fotografia removida.' }); dadosMudaram() } catch (e) { avisar({ texto: mensagemDeErro(e), erro: true }) }
  }
  const continuar = async () => {
    if (leitura || !aberto) { ir('relatorio'); return }
    // Guardar o rascunho é o que dá a etapa por concluída.
    const porGuardar = sujo || (etapa.estado !== 'concluida' && !x.estadoRelatorio)
    if (porGuardar && !(await gravar())) return
    fecharRectificacao(); avancar('relatorio')
  }
  return <>
    {ev.erro && <p className="estado estado-erro" role="alert">{ev.erro}</p>}
    <div className="inspector-fotos">
      {aberto && total < LIMITES_CAMPO.anexosPorRecurso && <label className="inspector-foto-nova"><span className="inspector-quadro folha"><Icone nome="camera" /></span><strong>Adicionar fotografia</strong><small>{total} de {LIMITES_CAMPO.anexosPorRecurso} adicionadas</small>
        <input type="file" accept="image/jpeg,image/png,image/webp" multiple disabled={ocupado} onChange={(e) => { const l = Array.from(e.target.files ?? []); e.target.value = ''; void juntar(l) }} /></label>}
      {(ev.dados ?? []).map((a) => { const nome = a.legenda || a.nomeFicheiro || 'Fotografia'; return <figure key={a.id} className="inspector-foto"><FotoServidor missaoId={x.id!} anexoId={a.id!} legenda={nome} /><figcaption>{nome}</figcaption><Selo tom="folha">Guardada</Selo>{aberto && <button type="button" aria-label={`Remover ${nome}`} onClick={() => void remover(a.id!)}><Icone nome="cruz" tamanho={16} /></button>}</figure> })}
      {pendentes.map((i) => i.tipo === 'evidencia' && <figure key={i.id} className="inspector-foto"><FotoLocal ficheiro={i.ficheiro} legenda={i.legenda ?? i.nome} /><figcaption>{i.legenda ?? i.nome}</figcaption><Selo tom="milho">Por enviar</Selo></figure>)}
    </div>
    {!aberto && total === 0 && <p className="secundario">Esta missão não tem fotografias.</p>}
    {aberto && total < LIMITES_CAMPO.anexosPorRecurso && <label className="campo"><span>Legenda das próximas fotografias (opcional)</span><input maxLength={500} value={legenda} onChange={(e) => setLegenda(e.target.value)} /></label>}
    <label className="campo"><span>Observações de campo</span><textarea rows={4} maxLength={8000} disabled={!aberto} value={texto.observacoes} onChange={(e) => escrever({ observacoes: e.target.value })} /></label>
    <p className="secundario pequeno">As observações passam para as constatações do relatório.</p>
    {aberto && total === 0 && <p className="secundario pequeno">Para avançar, junte pelo menos uma fotografia.</p>}
    <Rodape onVoltar={() => ir('visita')}><button type="button" className="botao" disabled={ocupado || (aberto && total === 0)} onClick={() => void continuar()}>Continuar <Icone nome="avancar" /></button></Rodape>
  </>
}

const CONCLUSOES = ['Evidência consistente com défice de precipitação', 'Evidência consistente com excesso de chuva', 'Danos compatíveis com praga ou doença', 'Falha de germinação ou desenvolvimento', 'Sem danos observáveis', 'Outra causa']
const MINIMO = 20

function Relatorio({ x, fazer, ocupado, ir, avancar, texto, escrever, sujo, gravar, editavel: aberto, dados }: TextoProps & { dados?: RelatorioMissaoV2Response }) {
  const sinistro = !x.propostaId // a validação de uma proposta não pede causa nem danos
  const danos = percentagem(texto.extensaoDanosPct)
  const [confirmar, setConfirmar] = useState(false)
  const falta = [
    texto.observacoes.trim().length < MINIMO && `constatações com pelo menos ${MINIMO} caracteres`,
    sinistro && !texto.causaProvavel && 'a conclusão técnica',
    sinistro && (danos === null || !(danos >= 0 && danos <= 100)) && 'a extensão dos danos, de 0 a 100 %',
    !sinistro && texto.dadosConfirmados === null && 'dizer se os dados conferem',
  ].filter(Boolean)
  const pedido = dados?.complementos?.findLast((c) => !c.aprovado && !c.respondidoEm)
  const enviar = async () => {
    setConfirmar(false)
    if (!(await gravar())) return
    if (await fazer({ tipo: 'enviarRelatorio' }, sinistro ? 'Relatório enviado à NOSSA.' : texto.dadosConfirmados ? 'Dados validados. O agricultor já pode pagar o prémio.' : 'Relatório enviado. A NOSSA vai decidir o que fazer com a proposta.')) avancar('complementos')
  }
  return <>
    {pedido && aberto && <Nota titulo="A NOSSA pediu um complemento">{pedido.texto}</Nota>}
    {!aberto && <p className="estado">{x.estadoRelatorio === 'Aprovado' ? (sinistro ? 'Relatório aprovado pela NOSSA.' : 'Dados validados. O agricultor já pode pagar o prémio.') : x.estado === 'Cancelada' ? 'A missão foi cancelada.' : x.estadoRelatorio === 'Enviado' ? 'Relatório enviado. A NOSSA está a revê-lo.' : 'O relatório já foi entregue e está à espera de envio ou revisão.'}</p>}
    <label className="campo"><span>Constatações</span><textarea rows={5} maxLength={8000} disabled={!aberto} value={texto.observacoes} onChange={(e) => escrever({ observacoes: e.target.value })} placeholder={x.propostaId ? 'Confirme a localização, a área, a cultura e os dados declarados na proposta' : 'Descreva o que observou na parcela'} /></label>
    {!sinistro && <fieldset className="inspector-veredicto" disabled={!aberto}><legend>Os dados da proposta conferem com o que viu na fazenda?</legend>
      <label><input type="radio" name="dados-confirmados" checked={texto.dadosConfirmados === true} onChange={() => escrever({ dadosConfirmados: true })} /><span><strong>Sim, validar os dados</strong><small>O agricultor passa a poder pagar o prémio.</small></span></label>
      <label><input type="radio" name="dados-confirmados" checked={texto.dadosConfirmados === false} onChange={() => escrever({ dadosConfirmados: false })} /><span><strong>Não conferem</strong><small>O pagamento continua bloqueado e a NOSSA é avisada.</small></span></label>
    </fieldset>}
    {sinistro && <label className="campo"><span>Conclusão técnica</span><select disabled={!aberto} value={texto.causaProvavel} onChange={(e) => escrever({ causaProvavel: e.target.value })}><option value="">Escolha uma conclusão</option>{[...CONCLUSOES, ...(texto.causaProvavel && !CONCLUSOES.includes(texto.causaProvavel) ? [texto.causaProvavel] : [])].map((c) => <option key={c}>{c}</option>)}</select></label>}
    <div className="inspector-form-linha">
      {sinistro && <label className="campo"><span>Extensão dos danos (%)</span><input type="number" min={0} max={100} step="any" disabled={!aberto} value={texto.extensaoDanosPct} onChange={(e) => escrever({ extensaoDanosPct: e.target.value })} /></label>}
      <label className="campo"><span>Fase da cultura (opcional)</span><input maxLength={100} disabled={!aberto} value={texto.faseCultura} onChange={(e) => escrever({ faseCultura: e.target.value })} /></label>
      <label className="campo"><span>Recomendação (opcional)</span><input maxLength={2000} disabled={!aberto} value={texto.recomendacao} onChange={(e) => escrever({ recomendacao: e.target.value })} /></label>
    </div>
    <Nota titulo="Conclusão técnica, não financeira">{x.propostaId ? 'Está a confirmar os dados que viu no local. O prémio e a cobertura são os da proposta.' : 'O relatório não decide nem autoriza qualquer indemnização.'}</Nota>
    {aberto && falta.length > 0 && <p className="secundario pequeno">Para enviar falta: {falta.join('; ')}.</p>}
    <Rodape onVoltar={() => ir('evidencias')}>
      {aberto ? <><button type="button" className="botao botao-sec" disabled={ocupado || !sujo} onClick={() => void gravar()}>Guardar rascunho</button><button type="button" className="botao" disabled={ocupado || falta.length > 0} onClick={() => setConfirmar(true)}>Enviar relatório <Icone nome="nuvem" /></button></>
        : <button type="button" className="botao" onClick={() => ir('complementos')}>Continuar <Icone nome="avancar" /></button>}
    </Rodape>
    {aberto && <DialogoConfirmar aberto={confirmar} titulo="Enviar o relatório à NOSSA?" confirmar="Enviar relatório" onCancelar={() => setConfirmar(false)} onConfirmar={() => void enviar()}>
      <p>Depois do envio, já não pode alterar esta missão, a não ser que a NOSSA peça um complemento.{!sinistro && texto.dadosConfirmados ? ' Ao validar os dados, o agricultor passa a poder pagar o prémio.' : ''}</p>
    </DialogoConfirmar>}
  </>
}

function Complementos({ x, ir, fila }: PassoProps) {
  const navegar = useNavigate()
  const pedidos = usePedido((s) => comCopia(`complementos-${x.id}`, () => campo.complementos(x.id!, { signal: s })), [x.id])
  const versoes = usePedido((s) => comCopia(`versoes-${x.id}`, () => campo.versoes(x.id!, { signal: s })), [x.id])
  return <>
    <Conteudo pedido={pedidos}>{(lista) => {
      const abertos = lista.filter((c) => !c.aprovado && !c.respondidoEm)
      return <>
        {abertos.length === 0 && <div className="inspector-vazio"><span className="inspector-quadro folha"><Icone nome="certo" tamanho={26} /></span><h3>Sem complementos pendentes</h3><p>{x.estadoRelatorio === 'Aprovado' ? 'A NOSSA aprovou o seu relatório.' : 'Quando a NOSSA solicitar informação adicional, verá aqui os pontos e o histórico de versões.'}</p></div>}
        {lista.length > 0 && <ul className="inspector-linhas">{lista.toReversed().map((c) => <li key={c.id}>
          <span className={`inspector-quadro ${abertos.includes(c) ? 'milho' : 'folha'}`}><Icone nome={abertos.includes(c) ? 'mensagem' : 'certo'} /></span>
          <div><strong>{c.aprovado ? `Versão ${c.versaoRevista} aprovada` : `Complemento à versão ${c.versaoRevista}`}</strong>{c.texto && <small>{c.texto}</small>}<small>{c.revistoPor} · {dataHora(c.revistoEm)}{c.respondidoEm ? ` · respondido na versão ${c.versaoResposta}` : ''}</small></div>
          {abertos.includes(c) ? <button type="button" className="botao" onClick={() => ir('relatorio')}>Corrigir e responder</button> : <Selo tom="folha">{c.aprovado ? 'Aprovado' : 'Respondido'}</Selo>}
        </li>)}</ul>}
      </>
    }}</Conteudo>
    {(versoes.dados?.length ?? 0) > 0 && <section><h3 className="inspector-subtitulo">Histórico de versões</h3><ul className="inspector-linhas">{versoes.dados!.toReversed().map((v) => <li key={v.id}><Icone nome="documento" /><div><strong>Versão {v.versao}</strong><small>{dataHora(v.enviadoEm)}{v.enviadoPor ? ` · ${v.enviadoPor}` : ''}</small><small>{v.observacoes}</small></div></li>)}</ul></section>}
    <Rodape onVoltar={() => ir('relatorio')}>{fila.length > 0 && <button type="button" className="botao botao-sec" onClick={() => void navegar('/inspector/sincronizacao')}>Ver envios por fazer</button>}
      <button type="button" className="botao" onClick={() => void navegar('/inspector/missoes')}>Escolher outra missão <Icone nome="avancar" /></button></Rodape>
  </>
}
