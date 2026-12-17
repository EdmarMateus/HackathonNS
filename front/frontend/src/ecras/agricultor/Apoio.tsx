/** A10 reportar problema, A11 pedidos e visitas, A12 avisos e conta. */
import { useMemo, useState } from 'react'
import { agricultor, auth, casos } from '../../api/servicos'
import { novaChaveIdempotencia } from '../../api/idempotencia'
import type { AssuntoCaso, CasoDetalheResponse } from '../../api/openapi-tipos'
import { usePedido } from '../../hooks/usePedido'
import { Conteudo, Vazio } from '../../componentes/Estados'
import { Icone } from '../../componentes/Icone'
import { useSessao } from '../../estado/sessao'
import { dadosMudaram } from '../../estado/dados'
import { Bloco, Cabecalho, Campos, data, dataHora, Etiqueta, ListaPaginada, mensagemDeErro, plural } from '../kit'

/** Limites reais do servidor (Campo:AnexoMaxBytes, AnexosMaxPorRecurso). */
export const ANEXO_MAX_BYTES = 2 * 1024 * 1024
export const ANEXOS_MAX = 6
const TIPOS_ACEITES = ['image/jpeg', 'image/png', 'image/webp']

const ASSUNTOS: [AssuntoCaso, string][] = [['Seca', 'Falta de chuva'], ['ExcessoChuva', 'Excesso de chuva'], ['Pragas', 'Pragas'], ['Pagamento', 'Pagamento'], ['Apolice', 'Apólice'], ['DadosFazenda', 'Dados da fazenda'], ['Reclamacao', 'Reclamação'], ['Outro', 'Outro']]

// ---------- A10 ----------
export function Problema() {
  const s = useSessao()
  const [form, setForm] = useState({ assunto: 'Seca' as AssuntoCaso, titulo: '', descricao: '' })
  const [fotos, setFotos] = useState<File[]>([])
  const [caso, setCaso] = useState<CasoDetalheResponse | null>(null)
  const [erro, setErro] = useState('')
  const [ocupado, setOcupado] = useState(false)
  // Chaves por acção: reutilizadas se o utilizador repetir depois de uma falha.
  const chaves = useMemo(() => ({ submeter: novaChaveIdempotencia('caso-submeter'), anexos: fotos.map((f) => novaChaveIdempotencia(`anexo-${f.size}`)) }), [fotos])

  function escolher(lista: FileList | null) {
    setErro('')
    const novos = Array.from(lista ?? [])
    const invalidos = novos.filter((f) => !TIPOS_ACEITES.includes(f.type) || f.size > ANEXO_MAX_BYTES)
    if (invalidos.length) setErro(`Só fotografias JPG, PNG ou WebP até 2 MB. ${plural(invalidos.length, 'ficheiro ficou', 'ficheiros ficaram')} de fora.`)
    setFotos((f) => [...f, ...novos.filter((x) => !invalidos.includes(x))].slice(0, ANEXOS_MAX))
  }

  async function enviar() {
    setErro(''); setOcupado(true)
    try {
      const c = caso ?? await casos.criar({ agricultorId: s.agricultorId ?? undefined, assunto: form.titulo || ASSUNTOS.find(([k]) => k === form.assunto)?.[1], descricao: form.descricao, assuntoCodigo: form.assunto, rascunho: true })
      setCaso(c)
      for (const [i, f] of fotos.entries()) {
        const fd = new FormData(); fd.append('ficheiro', f)
        await casos.anexar(c.id!, fd, chaves.anexos[i])
      }
      setCaso(await casos.submeter(c.id!, chaves.submeter)); setFotos([]); dadosMudaram()
    } catch (x) { setErro(`${mensagemDeErro(x)} O texto continua aqui; pode tentar de novo.`) } finally { setOcupado(false) }
  }

  if (caso?.estado && caso.estado !== 'Rascunho') return <Bloco><Cabecalho kicker={caso.referencia ?? caso.numero ?? undefined} titulo="Pedido enviado" accoes={<Etiqueta estado={caso.estado} nome={caso.estadoNome} />}>Resposta prevista até {data(caso.prazoResposta)}. Acompanhe em Pedidos e visitas.</Cabecalho></Bloco>
  return (
    <Bloco>
      <Cabecalho kicker="APOIO" titulo="Reportar um problema">A NOSSA responde pelo pedido. Pode juntar até {ANEXOS_MAX} fotografias de 2 MB cada.</Cabecalho>
      <div className="pilha">
        <label className="campo"><span>Assunto</span><select value={form.assunto} onChange={(e) => setForm({ ...form, assunto: e.target.value as AssuntoCaso })}>{ASSUNTOS.map(([k, r]) => <option key={k} value={k}>{r}</option>)}</select></label>
        <label className="campo"><span>Título (opcional)</span><input value={form.titulo} maxLength={200} onChange={(e) => setForm({ ...form, titulo: e.target.value })} /></label>
        <label className="campo"><span>O que aconteceu</span><textarea required rows={5} value={form.descricao} onChange={(e) => setForm({ ...form, descricao: e.target.value })} /></label>
        <label className="campo"><span>Fotografias (JPG, PNG ou WebP, máx. 2 MB cada, até {ANEXOS_MAX})</span><input type="file" accept="image/jpeg,image/png,image/webp" multiple onChange={(e) => escolher(e.target.files)} /></label>
        {fotos.length > 0 && <p className="secundario">{plural(fotos.length, 'fotografia escolhida', 'fotografias escolhidas')}: {fotos.map((f) => f.name).join(', ')}</p>}
        {erro && <p className="estado estado-erro" role="alert">{erro}</p>}
        <button className="botao" disabled={ocupado || form.descricao.trim().length < 5} onClick={enviar}>{ocupado ? 'A enviar…' : 'Enviar pedido'}</button>
      </div>
    </Bloco>
  )
}

// ---------- A11 ----------
export function Pedidos() {
  const lista = usePedido((s) => casos.listar({}, { signal: s }), [])
  const [aberto, setAberto] = useState('')
  return (
    <div className="pilha-g">
      <Bloco>
        <Cabecalho kicker="VISITAS" titulo="Visitas à sua parcela">Quando um inspector propõe uma data, confirme-a ou peça outra.</Cabecalho>
        <ListaPaginada carregar={(p, t, s) => agricultor.visitas(p, t, { signal: s })} singular="visita" pluralNome="visitas" vazio={{ titulo: 'Nenhuma visita marcada' }}>
          {(itens, recarregar) => <div className="pilha">{itens.map((v) => <article key={v.missaoId} className="bloco">
            <Cabecalho kicker={v.referencia ?? undefined} titulo={`${v.fazendaNome} · ${v.parcelaNome}`} accoes={<Etiqueta estado={v.estadoVisita ?? v.estado} nome={v.estadoVisitaNome ?? v.estadoNome} />}>{v.tipoNome}</Cabecalho>
            <Campos itens={[['Data proposta', dataHora(v.dataProposta)], ['Prazo', data(v.dataLimite)], ['Motivo', v.motivoVisita]]} />
            {v.podeResponder && <ResponderVisita missaoId={v.missaoId!} onFeito={recarregar} />}
          </article>)}</div>}
        </ListaPaginada>
      </Bloco>
      <Bloco>
        <Cabecalho kicker="PEDIDOS" titulo="Os seus pedidos" />
        <Conteudo pedido={lista} vazio={(l) => l.length === 0 ? <Vazio titulo="Ainda não fez nenhum pedido" /> : null}>
          {(l) => <div className="pilha"><p className="secundario">{plural(l.length, 'pedido', 'pedidos')}</p>{l.map((c) => <article key={c.id} className="bloco">
            <Cabecalho kicker={c.referencia ?? c.numero ?? undefined} titulo={c.assunto ?? 'Pedido'} accoes={<Etiqueta estado={c.estado} nome={c.estadoNome} />}>Aberto em {dataHora(c.criadoEm)}</Cabecalho>
            <button className="botao-texto" onClick={() => setAberto(aberto === c.id ? '' : c.id!)}>{aberto === c.id ? 'Fechar' : 'Ver mensagens'}</button>
            {aberto === c.id && <CasoConversa id={c.id!} />}
          </article>)}</div>}
        </Conteudo>
      </Bloco>
    </div>
  )
}

function ResponderVisita({ missaoId, onFeito }: { missaoId: string; onFeito: () => void }) {
  const chave = useMemo(() => novaChaveIdempotencia('visita'), [])
  const [novaData, setNovaData] = useState('')
  const [erro, setErro] = useState('')
  const [ocupado, setOcupado] = useState(false)
  async function responder(aceitar: boolean) {
    setErro(''); setOcupado(true)
    try { await agricultor.responderVisita(missaoId, aceitar ? { aceitar: true } : { aceitar: false, novaData: new Date(novaData).toISOString() }, chave); onFeito(); dadosMudaram() } catch (x) { setErro(mensagemDeErro(x)) } finally { setOcupado(false) }
  }
  return <div className="pilha">
    <div className="linha"><button className="botao" disabled={ocupado} onClick={() => responder(true)}>Confirmar a visita</button></div>
    <div className="linha"><label className="campo"><span>Ou pedir outra data</span><input type="datetime-local" value={novaData} onChange={(e) => setNovaData(e.target.value)} /></label><button className="botao botao-sec" disabled={ocupado || !novaData} onClick={() => responder(false)}>Pedir esta data</button></div>
    {erro && <p className="estado estado-erro" role="alert">{erro}</p>}
  </div>
}

/** Conversa do caso: o servidor já não envia notas internas ao agricultor; filtra-se também aqui por segurança. */
function CasoConversa({ id }: { id: string }) {
  const c = usePedido((s) => casos.obter(id, { signal: s }), [id])
  const [texto, setTexto] = useState('')
  const [erro, setErro] = useState('')
  async function enviar() {
    setErro('')
    try { await casos.mensagem(id, { texto, visivelAgricultor: true }); setTexto(''); c.recarregar() } catch (x) { setErro(mensagemDeErro(x)) }
  }
  return <Conteudo pedido={c}>{(d) => {
    const visiveis = (d.linhaDoTempo ?? []).filter((e) => e.visivelAgricultor !== false)
    return <div className="pilha">
      {visiveis.length === 0 ? <p className="secundario">Ainda sem mensagens.</p> : <ol className="pilha">{visiveis.map((e) => <li key={e.id}><small className="secundario">{dataHora(e.em)} · {e.perfil === 'Agricultor' ? 'Você' : 'NOSSA'}</small><p>{e.texto}</p></li>)}</ol>}
      {d.estado !== 'Concluido' && <div className="linha"><label className="campo"><span>Responder</span><input value={texto} onChange={(e) => setTexto(e.target.value)} /></label><button className="botao" disabled={texto.trim().length < 2} onClick={enviar}>Enviar</button></div>}
      {erro && <p className="estado estado-erro" role="alert">{erro}</p>}
    </div>
  }}</Conteudo>
}

// ---------- A12 ----------
export function Avisos() {
  const s = useSessao()
  const lista = usePedido((sig) => agricultor.notificacoes({ signal: sig }), [])
  const [senha, setSenha] = useState({ actual: '', nova: '' })
  const [msg, setMsg] = useState('')
  async function lida(id: string) { await agricultor.marcarLida(id).catch(() => undefined); lista.recarregar(); dadosMudaram() }
  async function alterar() {
    setMsg('')
    try { await auth.alterarPalavraPasse({ palavraPasseActual: senha.actual, palavraPasseNova: senha.nova }); setSenha({ actual: '', nova: '' }); setMsg('Palavra-passe alterada. As outras sessões foram terminadas.') } catch (x) { setMsg(mensagemDeErro(x)) }
  }
  return (
    <div className="pilha-g">
      <Bloco>
        <Cabecalho kicker="AVISOS" titulo="Avisos" />
        <Conteudo pedido={lista} vazio={(l) => l.length === 0 ? <Vazio titulo="Sem avisos" /> : null}>
          {(l) => <ol className="pilha"><p className="secundario">{plural(l.filter((n) => !n.lida).length, 'aviso por ler', 'avisos por ler')}</p>{l.map((n) => <li key={n.id} className="bloco">
            <p className="pequeno secundario">{dataHora(n.criadaEm)} · {n.tipoNome}</p><p><strong>{n.titulo}</strong></p><p>{n.mensagem}</p>
            {!n.lida && <button className="botao-texto" onClick={() => lida(n.id!)}><Icone nome="certo" tamanho={16} /> Marcar como lido</button>}
          </li>)}</ol>}
        </Conteudo>
      </Bloco>
      <Bloco>
        <Cabecalho kicker="CONTA" titulo={s.nome}>{s.eu?.email}</Cabecalho>
        <div className="pilha">
          <label className="campo"><span>Palavra-passe actual</span><input type="password" autoComplete="current-password" value={senha.actual} onChange={(e) => setSenha({ ...senha, actual: e.target.value })} /></label>
          <label className="campo"><span>Nova palavra-passe (mín. 10 caracteres)</span><input type="password" autoComplete="new-password" value={senha.nova} onChange={(e) => setSenha({ ...senha, nova: e.target.value })} /></label>
          <button className="botao botao-sec" disabled={!senha.actual || senha.nova.length < 10} onClick={alterar}>Alterar palavra-passe</button>
          {msg && <p role="status">{msg}</p>}
          <p className="secundario pequeno">Preferências de notificação: em breve.</p>
        </div>
      </Bloco>
    </div>
  )
}
