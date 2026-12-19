/** I02–I07: os seis passos da missão. Cada escrita passa pela fila offline; as leituras têm cópia local. */
import { useEffect, useState, type ReactNode } from 'react'
import { Navigate, useNavigate, useParams } from 'react-router'
import { campo } from '../../api/servicos'
import type { MissaoResponse, RelatorioMissaoV2Response, TipoImpedimento } from '../../api/openapi-tipos'
import { comCopia } from '../../campo/copiaLocal'
import { LIMITES_CAMPO, reduzirFotografia, validarEvidencia, type ItemFila, type OperacaoCampo } from '../../campo/fila'
import { novaChaveIdempotencia } from '../../api/idempotencia'
import { Carregando, Conteudo, Erro, Vazio } from '../../componentes/Estados'
import { Icone } from '../../componentes/Icone'
import { dadosMudaram } from '../../estado/dados'
import { usePedido } from '../../hooks/usePedido'
import { data, dataHora, Etiqueta, mensagemDeErro, numero } from '../kit'
import { CabecaMissao, ETAPAS, FotoLocal, FotoServidor, lembrarMissao, MapaMissao, Progresso, registar, rotaMissao, Selo, ultimaMissao, useFila } from './comum'

export function Missao() {
  const { id = '', passo = 'detalhe' } = useParams()
  if (passo === 'sincronizacao') return <Navigate to="/inspector/sincronizacao" replace />
  if (id === 'actual') return <MissaoActual passo={passo} />
  return <MissaoAberta key={id} id={id} passo={ETAPAS.some((e) => e.slug === passo) ? passo : 'detalhe'} />
}

/** O menu lateral aponta para "actual": a última missão aberta ou, na falta dela, a mais urgente. */
function MissaoActual({ passo }: { passo: string }) {
  const ultima = ultimaMissao()
  const d = usePedido(ultima ? null : (s) => comCopia('inicio', () => campo.inicio({ signal: s })), [ultima])
  if (ultima) return <Navigate to={rotaMissao(ultima, passo)} replace />
  return <Conteudo pedido={d}>{(x) => {
    const id = x.prioritarias?.[0]?.id ?? x.atribuidas?.[0]?.id ?? x.proximasTarefas?.[0]?.missaoId
    return id ? <Navigate to={rotaMissao(id, passo)} replace /> : <section className="bloco"><Vazio titulo="Sem missões atribuídas">Quando a NOSSA lhe atribuir uma missão, pode prepará-la aqui.</Vazio></section>
  }}</Conteudo>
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
type PassoProps = { x: MissaoResponse; fila: ItemFila[]; fazer: Fazer; ocupado: boolean; ir: (slug: string) => void; avisar: (a: Aviso | null) => void }

function MissaoAberta({ id, passo }: { id: string; passo: string }) {
  const navegar = useNavigate()
  const m = usePedido((s) => comCopia(`missao-${id}`, () => campo.missao(id, { signal: s })), [id])
  const rel = usePedido((s) => comCopia(`relatorio-${id}`, () => campo.relatorio(id, { signal: s })), [id])
  const fila = useFila().filter((i) => i.missaoId === id)
  const [aviso, setAviso] = useState<Aviso | null>(null)
  const [ocupado, setOcupado] = useState(false)
  // O texto vive aqui para não se perder ao mudar de passo; nunca é substituído por cima do que o inspector já escreveu.
  const [escrito, setEscrito] = useState<Rascunho | null>(null)
  const naFila = fila.findLast((i) => i.tipo === 'gravarRelatorio')
  const guardado = naFila?.tipo === 'gravarRelatorio' ? naFila.corpo : rel.dados?.rascunho ?? rel.dados?.versoes?.at(-1)
  const texto = escrito ?? (guardado ? paraRascunho(guardado) : VAZIO)

  useEffect(() => { if (m.dados) lembrarMissao(id) }, [id, m.dados])
  useEffect(() => { if (m.erro && !m.dados && ultimaMissao() === id) lembrarMissao(null) }, [id, m.erro, m.dados])
  useEffect(() => { setAviso(null) }, [passo])

  const fazer: Fazer = async (op, sucesso) => {
    setAviso(null); setOcupado(true)
    try {
      const r = await registar(id, op)
      if (r.estado === 'rejeitada') { setAviso({ texto: r.erro ?? 'O servidor recusou o pedido.', erro: true }); return false }
      setAviso({ texto: r.estado === 'enviada' ? sucesso : 'Guardado neste dispositivo. Será enviado quando houver ligação.' })
      return true
    } catch (e) { setAviso({ texto: mensagemDeErro(e), erro: true }); return false } finally { setOcupado(false) }
  }
  const gravar = async () => {
    const ok = await fazer({ tipo: 'gravarRelatorio', corpo: paraCorpo(texto) }, 'Rascunho guardado.')
    return ok
  }
  const ir = (slug: string) => navegar(rotaMissao(id, slug))

  if (m.erro && !m.dados) return <Erro mensagem={m.erro} onRepetir={m.recarregar} />
  if (!m.dados) return <Carregando />
  const x = m.dados
  const comum: PassoProps = { x, fila, fazer, ocupado, ir, avisar: setAviso }
  const doTexto = { ...comum, texto, escrever: (r: Partial<Rascunho>) => setEscrito({ ...texto, ...r }), sujo: escrito !== null, gravar, editavel: editavel(x, fila) }
  return <div className="inspector-missao">
    <section className="bloco inspector-cartao">
      <CabecaMissao titulo={ETAPAS.find((e) => e.slug === passo)!.nome} missao={x} porEnviar={fila.length} />
      {x.estado === 'Cancelada' && <Nota titulo="Missão cancelada">{x.motivoCancelamento ?? 'A NOSSA cancelou esta missão.'}</Nota>}
      {x.impedimento && <Nota titulo={`Visita impedida: ${x.impedimento.tipoNome}`}>{x.impedimento.descricao} · {dataHora(x.impedimento.em)}. Proponha outra data ao agricultor.</Nota>}
      {aviso && <p role={aviso.erro ? 'alert' : 'status'} className={`estado ${aviso.erro ? 'estado-erro' : ''}`}>{aviso.texto}</p>}
      {passo === 'detalhe' && <Detalhe {...comum} />}
      {passo === 'preparacao' && <Preparacao {...comum} />}
      {passo === 'visita' && <Visita {...comum} />}
      {passo === 'evidencias' && <Evidencias {...doTexto} />}
      {passo === 'relatorio' && <Relatorio {...doTexto} dados={rel.dados} />}
      {passo === 'complementos' && <Complementos {...comum} />}
    </section>
    <Progresso missao={x} actual={passo} />
  </div>
}

const activa = (x: MissaoResponse) => x.estado === 'Atribuida' || x.estado === 'EmCurso'
/** O relatório e as fotografias mudam até ao envio, e de novo quando a NOSSA pede complemento. */
const editavel = (x: MissaoResponse, fila: ItemFila[]) => !fila.some((i) => i.tipo === 'enviarRelatorio')
  && (activa(x) ? x.estadoRelatorio !== 'Enviado' : x.estado === 'Concluida' && x.estadoRelatorio === 'ComplementoPedido')

function Nota({ titulo, children }: { titulo: string; children: ReactNode }) {
  return <p className="inspector-nota" role="note"><Icone nome="info" tamanho={20} /><span><strong>{titulo}</strong><small>{children}</small></span></p>
}

function Rodape({ onVoltar, children }: { onVoltar: () => void; children: ReactNode }) {
  return <footer className="inspector-rodape"><button type="button" className="botao botao-sec" onClick={onVoltar}><Icone nome="voltar" /> Voltar</button><div>{children}</div></footer>
}

function Detalhe({ x, fazer, ocupado, ir, fila }: PassoProps) {
  const navegar = useNavigate()
  const [contacto, setContacto] = useState('')
  const [marcar, setMarcar] = useState(false)
  const [quando, setQuando] = useState('')
  const [nota, setNota] = useState('')
  const porMarcar = !x.estadoVisita || x.estadoVisita === 'Recusada'
  const porEnviar = fila.some((i) => i.tipo === 'proporVisita')
  const propor = async (iso: string, sucesso: string) => {
    if (await fazer({ tipo: 'proporVisita', corpo: { data: iso, motivo: nota.trim() || null } }, sucesso)) { setMarcar(false); setQuando(''); setNota('') }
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
    {activa(x) && <div className="inspector-marcar">
      {x.estadoVisita === 'Reagendada' && <button type="button" className="botao" disabled={ocupado} onClick={() => void propor(x.dataProposta!, 'Visita confirmada. O agricultor foi avisado.')}>Aceitar a data pedida</button>}
      {porMarcar || marcar ? <form className="inspector-form" onSubmit={(e) => { e.preventDefault(); void propor(new Date(quando).toISOString(), 'Data proposta. O agricultor vai confirmar.') }}>
        <label className="campo"><span>Data e hora</span><input type="datetime-local" required value={quando} max={`${x.dataLimite}T23:59`} onChange={(e) => setQuando(e.target.value)} /></label>
        <label className="campo"><span>Nota para o agricultor (opcional)</span><input maxLength={500} value={nota} onChange={(e) => setNota(e.target.value)} /></label>
        <button className="botao" disabled={ocupado || !quando}>Propor visita</button>
      </form> : <button type="button" className="botao botao-sec" onClick={() => setMarcar(true)}>Propor outra data</button>}
    </div>}
    <Rodape onVoltar={() => navegar('/inspector')}><button type="button" className="botao" onClick={() => ir('preparacao')}>Continuar <Icone nome="avancar" /></button></Rodape>
  </>
}

const ITENS = ['Contacto confirmado', 'Acesso ao local validado', 'Colete e identificação', 'Telemóvel com bateria', 'Pacote offline da missão']

function Preparacao({ x, fila, fazer, ocupado, ir }: PassoProps) {
  const naFila = fila.findLast((i) => i.tipo === 'preparacao')
  const guardada = naFila?.tipo === 'preparacao' ? naFila.corpo : x.preparacao
  const [mudou, setMudou] = useState<{ checklist: string[]; notas: string } | null>(null)
  const { checklist, notas } = mudou ?? { checklist: guardada?.checklist ?? [], notas: guardada?.notas ?? '' }
  const itens = [...ITENS, ...checklist.filter((c) => !ITENS.includes(c))]
  const continuar = async () => {
    if (mudou && activa(x) && !(await fazer({ tipo: 'preparacao', corpo: { checklist, notas: notas.trim() || null } }, 'Preparação guardada.'))) return
    ir('visita')
  }
  return <>
    <ul className="inspector-checklist">{itens.map((c) => <li key={c}><label>
      <input type="checkbox" disabled={!activa(x)} checked={checklist.includes(c)} onChange={(e) => setMudou({ notas, checklist: e.target.checked ? [...checklist, c] : checklist.filter((v) => v !== c) })} />
      <strong>{c}</strong><small>{checklist.includes(c) ? 'Concluído' : 'Por preparar'}</small>
    </label></li>)}</ul>
    <label className="campo"><span>Notas</span><textarea rows={2} maxLength={2000} disabled={!activa(x)} value={notas} onChange={(e) => setMudou({ checklist, notas: e.target.value })} /></label>
    {x.preparadaEm && <p className="secundario pequeno">Guardada em {dataHora(x.preparadaEm)}.</p>}
    <Rodape onVoltar={() => ir('detalhe')}><button type="button" className="botao" disabled={ocupado} onClick={() => void continuar()}>Continuar <Icone nome="avancar" /></button></Rodape>
  </>
}

const IMPEDIMENTOS: [TipoImpedimento, string][] = [['Ausencia', 'Agricultor ausente'], ['Acesso', 'Sem acesso ao local'], ['Seguranca', 'Condições de segurança'], ['Outro', 'Outro motivo']]

function Visita({ x, fila, fazer, ocupado, ir, avisar }: PassoProps) {
  const [aLocalizar, setALocalizar] = useState(false)
  const [aberto, setAberto] = useState(false)
  const [tipo, setTipo] = useState<TipoImpedimento>('Ausencia')
  const [descricao, setDescricao] = useState('')
  const chegadaPorEnviar = fila.some((i) => i.tipo === 'checkIn')
  const iniciada = x.estado === 'EmCurso' || fila.some((i) => i.tipo === 'iniciar')
  function chegada() {
    avisar(null)
    if (!navigator.geolocation) { avisar({ texto: 'Este dispositivo não dá a localização. Use "Iniciar visita" e descreva o local no relatório.', erro: true }); return }
    setALocalizar(true)
    navigator.geolocation.getCurrentPosition(
      (p) => { setALocalizar(false); void fazer({ tipo: 'checkIn', corpo: { latitude: p.coords.latitude, longitude: p.coords.longitude, precisaoM: p.coords.accuracy } }, 'Chegada registada.') },
      () => { setALocalizar(false); avisar({ texto: 'Não foi possível obter a localização. Autorize o GPS e tente de novo.', erro: true }) }, { enableHighAccuracy: true, timeout: 20000 })
  }
  const c = x.checkIn
  return <>
    <MapaMissao missao={x} />
    <div className="inspector-chegada">
      <span className="inspector-quadro folha"><Icone nome="navegar" /></span>
      <div><strong>{c ? 'Chegada registada' : chegadaPorEnviar ? 'Chegada por enviar' : 'Localização da chegada'}</strong>
        <small>{c ? [dataHora(c.em), c.distanciaM != null && `a ${numero(c.distanciaM)} m da fazenda`, c.precisaoM != null && `precisão de ${numero(Math.round(c.precisaoM))} metros`].filter(Boolean).join(' · ') : activa(x) ? 'Pedida ao telemóvel quando registar a chegada' : 'Sem registo de chegada'}</small>
        {c?.aviso && <small className="erro-texto">{c.aviso}</small>}</div>
      {activa(x) && <button type="button" className={`botao ${c ? 'botao-sec' : ''}`} disabled={ocupado || aLocalizar} onClick={chegada}>{aLocalizar ? 'A localizar…' : c ? 'Registar de novo' : 'Registar chegada'}</button>}
    </div>
    {activa(x) && <div className="inspector-opcoes">
      <button type="button" disabled={ocupado || iniciada} onClick={() => void fazer({ tipo: 'iniciar' }, 'Visita iniciada.')}><Icone nome="certo" tamanho={34} /><strong>{iniciada ? 'Visita iniciada' : 'Iniciar visita'}</strong><small>{iniciada ? x.iniciadaEm ? dataHora(x.iniciadaEm) : 'Por enviar' : 'Condições seguras'}</small></button>
      <button type="button" aria-expanded={aberto} onClick={() => setAberto(!aberto)}><Icone nome="info" tamanho={24} /><strong>Registar impedimento</strong><small>Ausência, acesso ou segurança</small></button>
    </div>}
    {aberto && activa(x) && <form className="inspector-form" onSubmit={(e) => {
      e.preventDefault()
      void fazer({ tipo: 'impedimento', corpo: { tipo, descricao: descricao.trim() } }, 'Impedimento registado. A NOSSA e o agricultor foram avisados.').then((ok) => { if (ok) { setAberto(false); setDescricao('') } })
    }}>
      <label className="campo"><span>Motivo</span><select value={tipo} onChange={(e) => setTipo(e.target.value as TipoImpedimento)}>{IMPEDIMENTOS.map(([v, n]) => <option key={v} value={v}>{n}</option>)}</select></label>
      <label className="campo"><span>O que aconteceu</span><textarea rows={3} required minLength={5} maxLength={1000} value={descricao} onChange={(e) => setDescricao(e.target.value)} /></label>
      <p className="secundario pequeno">A data marcada é anulada e terá de propor outra.</p>
      <button className="botao" disabled={ocupado || descricao.trim().length < 5}>Registar impedimento</button>
    </form>}
    <Rodape onVoltar={() => ir('preparacao')}><button type="button" className="botao" onClick={() => ir('evidencias')}>Continuar <Icone nome="avancar" /></button></Rodape>
  </>
}

type TextoProps = PassoProps & { texto: Rascunho; escrever: (r: Partial<Rascunho>) => void; sujo: boolean; gravar: () => Promise<boolean>; editavel: boolean }

function Evidencias({ x, fila, fazer, ocupado, ir, avisar, texto, escrever, sujo, gravar, editavel: aberto }: TextoProps) {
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
  const continuar = async () => { if (sujo && aberto && !(await gravar())) return; ir('relatorio') }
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
    <Rodape onVoltar={() => ir('visita')}><button type="button" className="botao" disabled={ocupado} onClick={() => void continuar()}>Continuar <Icone nome="avancar" /></button></Rodape>
  </>
}

const CONCLUSOES = ['Evidência consistente com défice de precipitação', 'Evidência consistente com excesso de chuva', 'Danos compatíveis com praga ou doença', 'Falha de germinação ou desenvolvimento', 'Sem danos observáveis', 'Outra causa']
const MINIMO = 20

function Relatorio({ x, fila, fazer, ocupado, ir, texto, escrever, sujo, gravar, editavel: aberto, dados }: TextoProps & { dados?: RelatorioMissaoV2Response }) {
  const sinistro = !x.propostaId // a validação de uma proposta não pede causa nem danos
  const danos = percentagem(texto.extensaoDanosPct)
  const semVisita = !sinistro && activa(x) && !x.checkIn && !fila.some((i) => i.tipo === 'checkIn')
  const falta = [
    semVisita && 'registar a chegada à fazenda, em Visita de campo',
    texto.observacoes.trim().length < MINIMO && `constatações com pelo menos ${MINIMO} caracteres`,
    sinistro && !texto.causaProvavel && 'a conclusão técnica',
    sinistro && (danos === null || !(danos >= 0 && danos <= 100)) && 'a extensão dos danos, de 0 a 100 %',
    !sinistro && texto.dadosConfirmados === null && 'dizer se os dados conferem',
  ].filter(Boolean)
  const pedido = dados?.complementos?.findLast((c) => !c.aprovado && !c.respondidoEm)
  const enviar = async () => {
    if (!(await gravar())) return
    if (await fazer({ tipo: 'enviarRelatorio' }, sinistro ? 'Relatório enviado à NOSSA.' : texto.dadosConfirmados ? 'Dados validados. O agricultor já pode pagar o prémio.' : 'Relatório enviado. A NOSSA vai decidir o que fazer com a proposta.')) ir('complementos')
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
      {aberto ? <><button type="button" className="botao botao-sec" disabled={ocupado || !sujo} onClick={() => void gravar()}>Guardar rascunho</button><button type="button" className="botao" disabled={ocupado || falta.length > 0} onClick={() => void enviar()}>Enviar relatório <Icone nome="nuvem" /></button></>
        : <button type="button" className="botao" onClick={() => ir('complementos')}>Continuar <Icone nome="avancar" /></button>}
    </Rodape>
  </>
}

function Complementos({ x, ir }: PassoProps) {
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
    <Rodape onVoltar={() => ir('relatorio')}><button type="button" className="botao" onClick={() => navegar('/inspector/sincronizacao')}>Continuar <Icone nome="avancar" /></button></Rodape>
  </>
}
