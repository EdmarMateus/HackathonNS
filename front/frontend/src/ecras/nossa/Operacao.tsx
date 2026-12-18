/** N02 agricultores, N04 produtos, N06 propostas e apólices, N07 cobranças, N09 eventos, N10 casos, N11 pagamentos, N13 missões, N14 relatórios e equipa. */
import { useMemo, useRef, useState } from 'react'
import { Link, useParams } from 'react-router'
import { casos, regras, staff } from '../../api/servicos'
import { ApiErro } from '../../api/erros'
import { novaChaveIdempotencia } from '../../api/idempotencia'
import type { PerfilUtilizador, PrioridadeCaso, TipoMissao } from '../../api/openapi-tipos'
import { ehCulturaMvp, nomeCulturaMvp } from '../../dominio/mvp'
import { usePedido } from '../../hooks/usePedido'
import { Conteudo, SemEndpoint, Vazio } from '../../componentes/Estados'
import { Icone } from '../../componentes/Icone'
import { temPermissao, useSessao } from '../../estado/sessao'
import { dadosMudaram } from '../../estado/dados'
import { aoa, Bloco, Cabecalho, Campos, data, dataHora, Etiqueta, estadoPagamentoTexto, EtiquetaIlustrativa, FaixaSimulado, ListaPaginada, mensagemDeErro, mm, numero, percentagem, plural, Separadores } from '../kit'

function useAccao() {
  const [erro, setErro] = useState('')
  const [ocupado, setOcupado] = useState(false)
  async function correr(f: () => Promise<unknown>, depois?: () => void) {
    setErro(''); setOcupado(true)
    try { await f(); depois?.(); dadosMudaram() } catch (x) { setErro(mensagemDeErro(x)) } finally { setOcupado(false) }
  }
  return { erro, ocupado, correr, setErro }
}
const Erro = ({ texto }: { texto: string }) => (texto ? <p className="estado estado-erro" role="alert">{texto}</p> : null)

// ---------- N02 ----------
export function Agricultores() {
  const [q, setQ] = useState('')
  return (
    <Bloco>
      <Cabecalho kicker="CARTEIRA" titulo="Agricultores" accoes={<label className="campo"><span>Procurar</span><input value={q} onChange={(e) => setQ(e.target.value)} placeholder="Nome" /></label>} />
      <ListaPaginada carregar={(p, t, s) => staff.agricultores(p, t, { q: q || undefined }, { signal: s })} deps={[q]} singular="agricultor" pluralNome="agricultores" vazio={{ titulo: 'Nenhum agricultor encontrado' }}>
        {(itens) => <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Agricultor</th><th>Contacto</th><th>Província</th><th className="num">Fazendas</th><th className="num">Área</th><th className="num">Apólices activas</th><th>Última actividade</th></tr></thead><tbody>
          {itens.map((a) => <tr key={a.id}><td><strong>{a.nome}</strong></td><td>{a.contacto ?? '—'}</td><td>{a.provinciaNome ?? a.provincia}{a.municipio && ` · ${a.municipio}`}</td><td className="num">{numero(a.fazendas ?? 0)}</td><td className="num">{numero(a.areaHa ?? 0)} ha</td><td className="num">{numero(a.apolicesActivas ?? 0)}</td><td>{dataHora(a.ultimaActividade)}</td></tr>)}
        </tbody></table></div>}
      </ListaPaginada>
      <p className="secundario pequeno">Contactos mascarados. Exportação CSV: em breve.</p>
    </Bloco>
  )
}

// ---------- N04 ----------
export function Produtos() {
  const p = usePedido((s) => regras.produtos(true, { signal: s }), [])
  return (
    <Bloco>
      <Cabecalho kicker="PRODUTO" titulo="Produtos de seguro" accoes={<Link className="botao botao-sec" to="/nossa/parametros">Regras e aprovações</Link>} />
      <Conteudo pedido={p} vazio={(l) => !l.some((x) => ehCulturaMvp(x.cultura)) ? <Vazio titulo="Sem produtos" /> : null}>
        {(l) => <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Produto</th><th>Cultura</th><th>Região</th><th className="num">Versão</th><th className="num">Taxa</th><th className="num">Capital/ha</th><th className="num">Em vigor</th><th>Estado</th></tr></thead><tbody>
          {l.filter((x) => ehCulturaMvp(x.cultura)).map((x) => <tr key={x.id}><td><strong>{x.nome}</strong>{x.demo && <> <EtiquetaIlustrativa estado="Ilustrativo" /></>}</td><td>{nomeCulturaMvp(x.cultura, x.culturaNome)}</td><td>{x.regiaoNome ?? '—'}</td><td className="num">v{x.versao}</td><td className="num">{percentagem(x.taxaPremio ?? 0)}</td><td className="num">{aoa(x.capitalPorHectare ?? 0, { casas: false })}</td><td className="num">{numero(x.apolicesEmVigor ?? 0)}</td><td><Etiqueta estado={x.activo ? 'Activo' : 'Inactivo'} /></td></tr>)}
        </tbody></table></div>}
      </Conteudo>
    </Bloco>
  )
}

// ---------- N06 ----------
export function PropostasApolices() {
  const [aba, setAba] = useState<'propostas' | 'apolices'>('propostas')
  const s = useSessao()
  const a = useAccao()
  return (
    <div className="pilha-g">
      <Separadores abas={[['propostas', 'Propostas'], ['apolices', 'Apólices']]} activa={aba} onMudar={setAba} />
      <Erro texto={a.erro} />
      {aba === 'propostas'
        ? <Bloco><ListaPaginada carregar={(p, t, sig) => staff.propostas(p, t, {}, { signal: sig })} singular="proposta" pluralNome="propostas" vazio={{ titulo: 'Sem propostas' }}>
          {(itens, recarregar) => <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Proposta</th><th>Agricultor</th><th>Parcela</th><th>Produto</th><th className="num">Capital</th><th className="num">Prémio</th><th>Estado</th><th /></tr></thead><tbody>
            {itens.map((p) => <tr key={p.id}><td><strong>{p.referencia}</strong><br /><small className="secundario">{dataHora(p.criadaEm)}</small></td><td>{p.agricultor?.nome}</td><td>{p.parcela?.nome} · {p.provincia}</td><td>{p.produto?.nome}</td><td className="num">{aoa(p.capital ?? 0, { casas: false })}</td><td className="num">{aoa(p.premio ?? 0)}</td><td><Etiqueta estado={p.estado} nome={p.estadoNome} /></td>
              <td>{p.estado === 'ProntaAEmitir' && temPermissao(s, 'PodeEmitirApolice') && <button className="botao-texto" disabled={a.ocupado} onClick={() => a.correr(() => staff.emitir(p.id!), recarregar)}>Emitir apólice</button>}</td></tr>)}
          </tbody></table></div>}
        </ListaPaginada></Bloco>
        : <Bloco><ListaPaginada carregar={(p, t, sig) => staff.apolices(p, t, {}, { signal: sig })} singular="apólice" pluralNome="apólices" vazio={{ titulo: 'Sem apólices' }}>
          {(itens) => <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Apólice</th><th>Agricultor</th><th>Parcela</th><th>Produto</th><th className="num">Capital</th><th>Vigência</th><th>Estado</th><th>Cobertura</th></tr></thead><tbody>
            {itens.map((p) => <tr key={p.id}><td><strong>{p.referencia ?? p.numero}</strong></td><td>{p.agricultor?.nome}</td><td>{p.parcela?.nome} · {p.provincia}</td><td>{p.produto?.nome}</td><td className="num">{aoa(p.capital ?? 0, { casas: false })}</td><td>{p.vigencia ? `${data(p.vigencia.inicio)} a ${data(p.vigencia.fim)}` : '—'}</td><td><Etiqueta estado={p.estado} nome={p.estadoNome} /></td><td><Etiqueta estado={p.estadoCobertura} nome={p.estadoCoberturaNome} /></td></tr>)}
          </tbody></table></div>}
        </ListaPaginada></Bloco>}
    </div>
  )
}

// ---------- N07 ----------
export function Cobrancas() {
  const s = useSessao()
  const a = useAccao()
  // Uma chave por cobrança, reutilizada se o utilizador repetir a confirmação.
  const chaves = useRef(new Map<string, string>())
  const chave = (id: string) => { const m = chaves.current; if (!m.has(id)) m.set(id, novaChaveIdempotencia('premio-confirmar')); return m.get(id)! }
  return (
    <div className="pilha-g">
      <FaixaSimulado texto="cobranças de prémio simuladas; 'Paga' só quando o estado o confirma" />
      <Erro texto={a.erro} />
      <Bloco>
        <Cabecalho kicker="FINANCEIRO" titulo="Cobranças de prémio" />
        <ListaPaginada carregar={(p, t, sig) => staff.cobrancas(p, t, {}, { signal: sig })} singular="cobrança" pluralNome="cobranças" vazio={{ titulo: 'Sem cobranças' }}>
          {(itens, recarregar) => <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Proposta</th><th>Agricultor</th><th className="num">Valor</th><th>Referência</th><th>Método</th><th>Estado</th><th>Pedido / confirmado</th><th /></tr></thead><tbody>
            {itens.map((c) => <tr key={c.id}><td><strong>{c.propostaReferencia}</strong></td><td>{c.agricultor?.nome} · {c.provincia}</td><td className="num">{aoa(c.valor ?? 0)}</td><td>{c.referenciaPagamento ?? '—'}</td><td>{c.metodo ?? '—'}</td><td><Etiqueta estado={c.estado} nome={estadoPagamentoTexto(c.estado, c.estadoNome)} /></td><td>{dataHora(c.pedidoEm)}<br /><small className="secundario">{c.confirmadoEm ? dataHora(c.confirmadoEm) : `expira ${dataHora(c.expiraEm)}`}</small></td>
              <td>{c.estado === 'Pendente' && temPermissao(s, 'PodeGerirPropriaCarteira') && <button className="botao-texto" disabled={a.ocupado} onClick={() => a.correr(() => staff.confirmarPremioSimulado(c.id!, chave(c.id!)), recarregar)}>Confirmar (simulado)</button>}</td></tr>)}
          </tbody></table></div>}
        </ListaPaginada>
      </Bloco>
    </div>
  )
}

// ---------- N11 ----------
export function Pagamentos() {
  const [aberto, setAberto] = useState('')
  const [estado, setEstado] = useState('')
  return (
    <div className="pilha-g">
      <FaixaSimulado texto="pagamentos de indemnização simulados; 'Recebida' só quando o estado o confirma" />
      <Bloco>
        <Cabecalho kicker="FINANCEIRO" titulo="Pagamentos de indemnização" accoes={<label className="campo"><span>Estado</span><select value={estado} onChange={(e) => setEstado(e.target.value)}><option value="">Todos</option><option value="AAutorizar">A autorizar</option><option value="Reservada">Reservada</option><option value="Enviada">Enviada</option><option value="Recebida">Recebida</option><option value="Rejeitada">Rejeitada</option><option value="Excepcao">Excepção</option></select></label>} />
        <ListaPaginada carregar={(p, t, sig) => staff.pagamentos(p, t, { estado: estado || undefined }, { signal: sig })} deps={[estado]} singular="pagamento" pluralNome="pagamentos" vazio={{ titulo: 'Sem pagamentos' }}>
          {(itens, recarregar) => <div className="pilha">{itens.map((p) => <article key={p.id} className="bloco">
            <Cabecalho kicker={p.referencia ?? undefined} titulo={`${aoa(p.valor ?? 0)} · ${p.agricultor?.nome ?? ''}`} accoes={<Etiqueta estado={p.estado} nome={estadoPagamentoTexto(p.estado, p.estadoNome)} />}>{p.apoliceReferencia} · {p.eventoReferencia} · {p.provincia} · criado por {p.criadoPor ?? 'sistema'} em {dataHora(p.criadoEm)}</Cabecalho>
            <button className="botao-texto" onClick={() => setAberto(aberto === p.id ? '' : p.id!)}>{aberto === p.id ? 'Fechar' : 'Ver cálculo e decidir'}</button>
            {aberto === p.id && <PagamentoDetalhe id={p.id!} onMudou={recarregar} />}
          </article>)}</div>}
        </ListaPaginada>
      </Bloco>
    </div>
  )
}

function PagamentoDetalhe({ id, onMudou }: { id: string; onMudou: () => void }) {
  const s = useSessao()
  const d = usePedido((sig) => staff.pagamento(id, { signal: sig }), [id])
  const chaves = useMemo(() => ({ autorizar: novaChaveIdempotencia('pag-autorizar'), rejeitar: novaChaveIdempotencia('pag-rejeitar') }), [])
  const [motivo, setMotivo] = useState('')
  const [erro, setErro] = useState('')
  const [sepFuncoes, setSepFuncoes] = useState(false)
  const [ocupado, setOcupado] = useState(false)
  async function fazer(f: () => Promise<unknown>) {
    setErro(''); setOcupado(true)
    try { await f(); d.recarregar(); onMudou(); dadosMudaram() } catch (x) {
      if (x instanceof ApiErro && x.separacaoDeFuncoes) { setSepFuncoes(true); setErro('Separação de funções: quem criou ou decidiu este pagamento não o pode autorizar. Outra pessoa da equipa tem de o fazer.') } else setErro(mensagemDeErro(x))
    } finally { setOcupado(false) }
  }
  const podeDecidir = temPermissao(s, 'PodeAutorizarPagamentos')
  return <Conteudo pedido={d}>{(p) => <div className="pilha">
    {p.calculo && <Campos itens={[['Valor observado', `${numero(p.calculo.valorObservado ?? 0)} ${p.calculo.unidade ?? ''}`], ['Limite', `${numero(p.calculo.limite ?? 0)} ${p.calculo.unidade ?? ''}`], ['Regra aplicada', p.calculo.regraAplicada], ['Versão do produto', `v${p.calculo.versaoProduto}`], ['Valor calculado', aoa(p.calculo.valorCalculado ?? 0)]]} />}
    <Campos itens={[['Decidido por', p.decididoPor ?? '—'], ['Autorizado por', p.autorizadoPor ?? '—'], ['Rejeitado por', p.rejeitadoPor ?? '—'], ['Motivo', p.motivoRejeicao ?? p.motivoExcepcao ?? '—']]} />
    {(p.etapas?.length ?? 0) > 0 && <ol className="linha">{p.etapas!.map((e) => <li key={e.codigo}><Etiqueta estado={e.estado} nome={e.nome} /> <small className="secundario">{e.em ? dataHora(e.em) : ''}</small></li>)}</ol>}
    {p.estado === 'AAutorizar' && podeDecidir && <>
      {p.podeAutorizar && !sepFuncoes
        ? <button className="botao" disabled={ocupado} onClick={() => fazer(() => staff.autorizarPagamento(id, chaves.autorizar))}>Autorizar pagamento (simulado)</button>
        : <p className="secundario"><Icone nome="info" tamanho={15} /> {p.motivoNaoPodeAutorizar ?? 'Separação de funções: outra pessoa tem de autorizar.'}</p>}
      <div className="linha"><label className="campo"><span>Motivo para rejeitar</span><input value={motivo} onChange={(e) => setMotivo(e.target.value)} /></label><button className="botao botao-sec" disabled={ocupado || motivo.trim().length < 5} onClick={() => fazer(() => staff.rejeitarPagamento(id, motivo, chaves.rejeitar))}>Rejeitar</button></div>
    </>}
    <Erro texto={erro} />
  </div>}</Conteudo>
}

// ---------- N09 ----------
export function Eventos() {
  const [aberto, setAberto] = useState('')
  return (
    <Bloco>
      <Cabecalho kicker="CLIMA" titulo="Eventos de chuva">Cada evento compara a fonte principal com o limite da apólice.</Cabecalho>
      <ListaPaginada carregar={(p, t, s) => staff.eventos(p, t, {}, { signal: s })} singular="evento" pluralNome="eventos" vazio={{ titulo: 'Sem eventos' }}>
        {(itens, recarregar) => <div className="pilha">{itens.map((e) => <article key={e.id} className="bloco">
          <Cabecalho kicker={e.referencia ?? undefined} titulo={`${e.agricultor?.nome ?? ''} · ${e.apoliceReferencia ?? e.apoliceNumero ?? ''}`} accoes={<Etiqueta estado={e.estado} nome={e.estadoNome} />}>{data(e.janelaInicio)} a {data(e.janelaFim)} · {e.provincia} · chuva {mm(e.chuvaMm ?? 0)} (normal {mm(e.normalMm ?? 0)}) · nível {e.nivel ?? '—'} · {aoa(e.valorCalculado ?? 0)}{e.consenso && ` · consenso ${e.consenso}`}</Cabecalho>
          <button className="botao-texto" onClick={() => setAberto(aberto === e.id ? '' : e.id!)}>{aberto === e.id ? 'Fechar' : 'Ver passos e decidir'}</button>
          {aberto === e.id && <EventoDetalhe id={e.id!} onMudou={recarregar} />}
        </article>)}</div>}
      </ListaPaginada>
    </Bloco>
  )
}

function EventoDetalhe({ id, onMudou }: { id: string; onMudou: () => void }) {
  const s = useSessao()
  const d = usePedido((sig) => staff.evento(id, { signal: sig }), [id])
  const a = useAccao()
  const [motivo, setMotivo] = useState('')
  return <Conteudo pedido={d}>{(e) => <div className="pilha">
    <Campos itens={[['Fonte', `${e.fonte ?? '—'}${e.fonteVersao ? ` (${e.fonteVersao})` : ''}`], ['Medido em', dataHora(e.medidoEm)], ['Limítrofe', e.limitrofe ? 'Sim, revisão humana' : 'Não'], ['Duplicado', e.duplicado ? 'Sim' : 'Não'], ['Pagamento', e.referenciaPagamento ?? '—']]} />
    {(e.passos?.length ?? 0) > 0 && <ol>{e.passos!.map((p) => <li key={p}>{p}</li>)}</ol>}
    {(e.motivos ?? []).map((m) => <p key={m} className="secundario pequeno">{m}</p>)}
    {e.estado === 'EmRevisao' && temPermissao(s, 'PodeHomologar') && <div className="linha">
      <label className="campo"><span>Motivo da decisão</span><input value={motivo} onChange={(x) => setMotivo(x.target.value)} /></label>
      <button className="botao" disabled={a.ocupado || motivo.trim().length < 5} onClick={() => a.correr(() => staff.decidirEvento(id, { aprovar: true, motivo }), () => { d.recarregar(); onMudou() })}>Aprovar</button>
      <button className="botao botao-sec" disabled={a.ocupado || motivo.trim().length < 5} onClick={() => a.correr(() => staff.decidirEvento(id, { aprovar: false, motivo }), () => { d.recarregar(); onMudou() })}>Rejeitar</button>
    </div>}
    <Erro texto={a.erro} />
  </div>}</Conteudo>
}

// ---------- N10 ----------
export function Casos() {
  const [estado, setEstado] = useState('')
  const lista = usePedido((s) => casos.listar({ estado: estado || undefined }, { signal: s }), [estado])
  return (
    <Bloco>
      <Cabecalho kicker="OPERAÇÃO" titulo="Casos e triagem" accoes={<label className="campo"><span>Estado</span><select value={estado} onChange={(e) => setEstado(e.target.value)}><option value="">Todos</option><option value="Aberto">Abertos</option><option value="EmAnalise">Em análise</option><option value="AguardaInformacao">A aguardar informação</option><option value="Decidido">Decididos</option><option value="Concluido">Concluídos</option></select></label>} />
      <Conteudo pedido={lista} vazio={(l) => l.length === 0 ? <Vazio titulo="Sem casos" /> : null}>
        {(l) => <div className="tabela-rolar"><p className="secundario">{plural(l.length, 'caso', 'casos')}</p><table className="tabela"><thead><tr><th>Caso</th><th>Agricultor</th><th>Assunto</th><th>Prioridade</th><th>Estado</th><th>Aberto</th></tr></thead><tbody>
          {l.map((c) => <tr key={c.id}><td><Link to={`/nossa/casos/${c.id}`}><strong>{c.referencia ?? c.numero}</strong></Link></td><td>{c.agricultor?.nome}</td><td>{c.assunto}<br /><small className="secundario">{c.tipoNome}</small></td><td><Etiqueta estado={c.prioridade} /></td><td><Etiqueta estado={c.estado} nome={c.estadoNome} /></td><td>{dataHora(c.criadoEm)}</td></tr>)}
        </tbody></table></div>}
      </Conteudo>
    </Bloco>
  )
}

export function CasoDetalhe() {
  const { id = '' } = useParams()
  const s = useSessao()
  const d = usePedido((sig) => casos.obter(id, { signal: sig }), [id])
  const a = useAccao()
  const [texto, setTexto] = useState('')
  const [interna, setInterna] = useState(false)
  const [prioridade, setPrioridade] = useState<PrioridadeCaso>('Normal')
  const [motivo, setMotivo] = useState('')
  const recarregar = () => d.recarregar()
  return (
    <div className="pilha-g">
      <Link to="/nossa/casos" className="botao-texto"><Icone nome="voltar" /> Casos</Link>
      <Conteudo pedido={d}>{(c) => <>
        <Bloco>
          <Cabecalho kicker={c.referencia ?? c.numero ?? undefined} titulo={c.assunto ?? 'Caso'} accoes={<Etiqueta estado={c.estado} nome={c.estadoNome} />}>{c.agricultor?.nome} · {c.tipoNome} · prazo {dataHora(c.prazoResposta)}</Cabecalho>
          <p>{c.descricao}</p>
          <Campos itens={[['Prioridade', c.prioridade], ['Classificação', c.classificacao ?? '—'], ['Apólice', c.apoliceNumero ?? '—'], ['Missão', c.missaoId ? <Link to="/nossa/missoes">ver missões</Link> : '—']]} />
        </Bloco>
        <Bloco>
          <Cabecalho titulo="Linha do tempo" />
          <ol className="pilha">{(c.linhaDoTempo ?? []).map((e) => <li key={e.id}><small className="secundario">{dataHora(e.em)} · {e.autor} · {e.perfil}{e.visivelAgricultor === false && ' · nota interna'}</small><p>{e.texto}</p></li>)}</ol>
          <div className="pilha">
            <label className="campo"><span>Mensagem</span><textarea rows={3} value={texto} onChange={(e) => setTexto(e.target.value)} /></label>
            <label className="linha"><input type="checkbox" checked={interna} onChange={(e) => setInterna(e.target.checked)} /> Nota interna (o agricultor não vê)</label>
            <button className="botao" disabled={a.ocupado || texto.trim().length < 2} onClick={() => a.correr(() => casos.mensagem(id, { texto, visivelAgricultor: !interna }), () => { setTexto(''); recarregar() })}>Enviar</button>
          </div>
        </Bloco>
        {(c.estado === 'Aberto' || c.estado === 'EmAnalise' || c.estado === 'AguardaInformacao') && <Bloco>
          <Cabecalho titulo="Triagem">A triagem classifica e define prioridade. Ao gravar um caso aberto, este passa a Em análise; pedir informação, decidir ou encerrar são acções separadas no fluxo abaixo.</Cabecalho>
          <div className="linha"><label className="campo"><span>Prioridade</span><select value={prioridade} onChange={(e) => setPrioridade(e.target.value as PrioridadeCaso)}><option>Baixa</option><option>Normal</option><option>Alta</option></select></label>
            <button className="botao botao-sec" disabled={a.ocupado} onClick={() => a.correr(() => casos.triagem(id, { prioridade, classificacao: c.assuntoCodigo ?? undefined }), recarregar)}>Gravar triagem</button></div>
        </Bloco>}
        {(c.decisoesPossiveis?.length ?? 0) > 0 && temPermissao(s, 'PodeDecidir') && <Bloco>
          <Cabecalho titulo="Decidir" />
          <label className="campo"><span>Motivo</span><input value={motivo} onChange={(e) => setMotivo(e.target.value)} /></label>
          <div className="linha">{c.decisoesPossiveis!.map((dp) => <button key={dp.tipo} className="botao botao-sec" disabled={a.ocupado || (dp.exigeMotivo && motivo.trim().length < 5)} onClick={() => a.correr(() => casos.decidir(id, { tipo: dp.tipo, motivo: motivo || null }), recarregar)}>{dp.rotulo}</button>)}</div>
        </Bloco>}
        <Erro texto={a.erro} />
      </>}</Conteudo>
    </div>
  )
}

// ---------- N13 ----------
export function Missoes() {
  const lista = usePedido((sig) => staff.missoes({}, { signal: sig }), [])
  const agricultores = usePedido((sig) => staff.agricultores(1, 100, {}, { signal: sig }), [])
  const inspectores = usePedido((sig) => staff.inspectores({ signal: sig }), [])
  const a = useAccao()
  const [nova, setNova] = useState({ tipo: 'VistoriaDeParcela' as TipoMissao, agricultorId: '', fazendaId: '', parcelaId: '', eventoSinistroId: '', objectivo: '', inspectorId: '', dataLimite: '', instrucoes: '' })
  const fazendas = usePedido(nova.agricultorId ? (sig) => staff.fazendas(nova.agricultorId, { signal: sig }) : null, [nova.agricultorId])
  const parcelas = usePedido(nova.fazendaId ? (sig) => staff.parcelas(nova.fazendaId, { signal: sig }) : null, [nova.fazendaId])
  const eventos = usePedido(nova.tipo === 'VerificacaoDeEvento' ? (sig) => staff.eventos(1, 100, {}, { signal: sig }) : null, [nova.tipo])
  const podeCriar = !!nova.agricultorId && !!nova.fazendaId && !!nova.parcelaId && !!nova.inspectorId && !!nova.dataLimite
    && !!nova.instrucoes.trim() && (nova.tipo !== 'Outro' || !!nova.objectivo.trim())
    && (nova.tipo !== 'VerificacaoDeEvento' || !!nova.eventoSinistroId)
  return (
    <div className="pilha-g">
      <Bloco>
        <Cabecalho kicker="OPERAÇÃO" titulo="Missões de campo" />
        <Conteudo pedido={lista} vazio={(l) => l.length === 0 ? <Vazio titulo="Sem missões" /> : null}>
          {(l) => <div className="tabela-rolar"><p className="secundario">{plural(l.length, 'missão', 'missões')}</p><table className="tabela"><thead><tr><th>Missão</th><th>Parcela</th><th>Inspector</th><th>Prazo</th><th>Visita</th><th>Estado</th><th /></tr></thead><tbody>
            {l.map((m) => <tr key={m.id}><td><strong>{m.referencia}</strong><br /><small className="secundario">{m.tipo === 'VistoriaDeParcela' ? 'Vistoria de parcela' : m.tipo === 'Outro' ? m.objectivo ?? 'Outra intervenção' : 'Verificação de evento'}</small></td><td>{m.parcela?.nomeFazenda} · {m.parcela?.nomeParcela}</td><td>{m.inspectorNome}</td><td>{data(m.dataLimite)}</td><td>{m.estadoVisita ?? '—'}{m.dataProposta && <><br /><small className="secundario">{dataHora(m.dataProposta)}</small></>}</td><td><Etiqueta estado={m.estado} /></td>
              <td>{(m.estado === 'Atribuida' || m.estado === 'EmCurso') && <button className="botao-texto" disabled={a.ocupado} onClick={() => { const motivo = window.prompt('Motivo do cancelamento'); if (motivo) void a.correr(() => staff.cancelarMissao(m.id!, motivo), lista.recarregar) }}>Cancelar</button>}</td></tr>)}
          </tbody></table></div>}
        </Conteudo>
        <Erro texto={a.erro} />
      </Bloco>
      <Bloco>
        <Cabecalho titulo="Nova missão" />
        <form className="pilha" onSubmit={(e) => {
          e.preventDefault()
          void a.correr(() => staff.criarMissao({
            tipo: nova.tipo,
            parcelaId: nova.parcelaId,
            eventoSinistroId: nova.tipo === 'VerificacaoDeEvento' ? nova.eventoSinistroId : null,
            inspectorId: nova.inspectorId,
            dataLimite: nova.dataLimite,
            instrucoes: nova.instrucoes.trim(),
            objectivo: nova.tipo === 'Outro' ? nova.objectivo.trim() : null,
          }), () => {
            lista.recarregar()
            setNova({ tipo: 'VistoriaDeParcela', agricultorId: '', fazendaId: '', parcelaId: '', eventoSinistroId: '', objectivo: '', inspectorId: '', dataLimite: '', instrucoes: '' })
          })
        }}>
          <label className="campo"><span>Tipo de intervenção</span><select required value={nova.tipo} onChange={(e) => {
            const tipo = e.target.value as TipoMissao
            setNova({ ...nova, tipo, eventoSinistroId: tipo === 'VerificacaoDeEvento' ? nova.eventoSinistroId : '', objectivo: tipo === 'Outro' ? nova.objectivo : '' })
          }}><option value="VistoriaDeParcela">Vistoria de parcela</option><option value="VerificacaoDeEvento">Verificação de evento</option><option value="Outro">Outro</option></select></label>
          {nova.tipo === 'Outro' && <label className="campo"><span>Tipo ou objectivo da intervenção</span><input required maxLength={1000} placeholder="Informe o tipo ou objectivo da intervenção" value={nova.objectivo} onChange={(e) => setNova({ ...nova, objectivo: e.target.value })} /></label>}
          <label className="campo"><span>Agricultor</span><select required value={nova.agricultorId} onChange={(e) => setNova({ ...nova, agricultorId: e.target.value, fazendaId: '', parcelaId: '' })}>
            <option value="">{agricultores.aCarregar ? 'A carregar agricultores…' : 'Escolha um agricultor…'}</option>
            {(agricultores.dados?.itens ?? []).map((agricultor) => <option key={agricultor.id} value={agricultor.id}>{agricultor.nome}</option>)}
          </select></label>
          {agricultores.erro && <Erro texto={`Não foi possível carregar os agricultores: ${agricultores.erro}`} />}
          <label className="campo"><span>Fazenda</span><select required disabled={!nova.agricultorId || fazendas.aCarregar} value={nova.fazendaId} onChange={(e) => setNova({ ...nova, fazendaId: e.target.value, parcelaId: '' })}>
            <option value="">{!nova.agricultorId ? 'Seleccione primeiro um agricultor…' : fazendas.aCarregar ? 'A carregar fazendas…' : 'Escolha uma fazenda…'}</option>
            {(fazendas.dados ?? []).map((fazenda) => <option key={fazenda.id} value={fazenda.id}>{fazenda.nome}</option>)}
          </select></label>
          {fazendas.erro && <Erro texto={`Não foi possível carregar as fazendas: ${fazendas.erro}`} />}
          <label className="campo"><span>Parcela</span><select required disabled={!nova.fazendaId || parcelas.aCarregar} value={nova.parcelaId} onChange={(e) => setNova({ ...nova, parcelaId: e.target.value })}>
            <option value="">{!nova.fazendaId ? 'Seleccione primeiro uma fazenda…' : parcelas.aCarregar ? 'A carregar parcelas…' : 'Escolha uma parcela…'}</option>
            {(parcelas.dados ?? []).map((parcela) => <option key={parcela.id} value={parcela.id}>{parcela.nome}</option>)}
          </select></label>
          {parcelas.erro && <Erro texto={`Não foi possível carregar as parcelas: ${parcelas.erro}`} />}
          {nova.tipo === 'VerificacaoDeEvento' && <>
            <label className="campo"><span>Evento a verificar</span><select required value={nova.eventoSinistroId} onChange={(e) => setNova({ ...nova, eventoSinistroId: e.target.value })}>
              <option value="">{eventos.aCarregar ? 'A carregar eventos…' : 'Escolha um evento…'}</option>
              {(eventos.dados?.itens ?? []).map((evento) => <option key={evento.id} value={evento.id}>{evento.referencia ?? evento.apoliceReferencia ?? evento.apoliceNumero} · {evento.agricultor?.nome}</option>)}
            </select></label>
            {eventos.erro && <Erro texto={`Não foi possível carregar os eventos: ${eventos.erro}`} />}
          </>}
          <label className="campo"><span>Inspector</span><select required disabled={inspectores.aCarregar || !!inspectores.erro} value={nova.inspectorId} onChange={(e) => setNova({ ...nova, inspectorId: e.target.value })}>
            <option value="">{inspectores.aCarregar ? 'A carregar inspectors…' : 'Escolha um inspector…'}</option>
            {(inspectores.dados ?? []).map((u) => <option key={u.id} value={u.id}>{u.nomeCompleto}</option>)}
          </select></label>
          {inspectores.erro && <Erro texto={`Não foi possível carregar os inspectors: ${inspectores.erro}`} />}
          <label className="campo"><span>Prazo</span><input required type="date" value={nova.dataLimite} onChange={(e) => setNova({ ...nova, dataLimite: e.target.value })} /></label>
          <label className="campo"><span>Instruções para o inspector</span><textarea required maxLength={2000} rows={3} value={nova.instrucoes} onChange={(e) => setNova({ ...nova, instrucoes: e.target.value })} /></label>
          <button className="botao" type="submit" disabled={a.ocupado || !podeCriar || inspectores.aCarregar}>Criar missão</button>
        </form>
      </Bloco>
    </div>
  )
}

// ---------- N14 ----------
export function RelatoriosEquipa() {
  const s = useSessao()
  const gestor = temPermissao(s, 'PodeGerirUtilizadores')
  const [aba, setAba] = useState<'auditoria' | 'equipa' | 'seguranca'>('auditoria')
  const abas: ['auditoria' | 'equipa' | 'seguranca', string][] = gestor ? [['auditoria', 'Auditoria'], ['equipa', 'Equipa'], ['seguranca', 'Segurança']] : [['auditoria', 'Auditoria']]
  return (
    <div className="pilha-g">
      <Separadores abas={abas} activa={aba} onMudar={setAba} />
      {aba === 'auditoria' && <Auditoria />}
      {aba === 'equipa' && gestor && <Equipa />}
      {aba === 'seguranca' && gestor && <Seguranca />}
      <SemEndpoint titulo="Relatórios exportáveis (CSV/PDF)">Em breve: ainda não há endpoint de exportação.</SemEndpoint>
    </div>
  )
}

function Auditoria() {
  const d = usePedido((s) => staff.auditoria(100, { signal: s }), [])
  return <Bloco><Cabecalho titulo="Últimas acções registadas" /><Conteudo pedido={d} vazio={(l) => l.length === 0 ? <Vazio titulo="Sem registos" /> : null}>
    {(l) => <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Quando</th><th>Quem</th><th>Acção</th><th>Entidade</th><th>Detalhe</th></tr></thead><tbody>
      {l.map((r) => <tr key={r.id}><td>{dataHora(r.em)}</td><td>{r.actor} <small className="secundario">({r.perfil})</small></td><td>{r.accao}</td><td>{r.entidade}</td><td className="secundario">{r.detalhe}</td></tr>)}
    </tbody></table></div>}
  </Conteudo></Bloco>
}

function Seguranca() {
  const d = usePedido((s) => staff.auditoriaSeguranca(100, { signal: s }), [])
  return <Bloco><Cabecalho titulo="Eventos de segurança" /><Conteudo pedido={d} vazio={(l) => l.length === 0 ? <Vazio titulo="Sem eventos" /> : null}>
    {(l) => <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Quando</th><th>Tipo</th><th>Conta</th><th>Detalhe</th></tr></thead><tbody>
      {l.map((r) => <tr key={r.id}><td>{dataHora(r.em)}</td><td>{r.tipo}</td><td>{r.emailMascarado ?? '—'}</td><td className="secundario">{r.detalhe}</td></tr>)}
    </tbody></table></div>}
  </Conteudo></Bloco>
}

function Equipa() {
  const a = useAccao()
  const [novo, setNovo] = useState({ email: '', nomeCompleto: '', perfil: 'Operador' as PerfilUtilizador, palavraPasse: '' })
  return <Bloco>
    <Cabecalho titulo="Equipa" />
    <ListaPaginada carregar={(p, t, s) => staff.utilizadores(p, t, {}, { signal: s })} singular="utilizador" pluralNome="utilizadores" vazio={{ titulo: 'Sem utilizadores' }}>
      {(itens, recarregar) => <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Nome</th><th>Email</th><th>Perfil</th><th>Estado</th><th>Último acesso</th><th /></tr></thead><tbody>
        {itens.map((u) => <tr key={u.id}><td>{u.nomeCompleto}</td><td>{u.email}</td><td>{u.perfil === 'Cliente' ? 'Agricultor' : u.perfil}</td><td><Etiqueta estado={u.estado} /></td><td>{dataHora(u.ultimoLoginEm)}</td>
          <td>{u.estado === 'Activo'
            ? <button className="botao-texto" disabled={a.ocupado} onClick={() => a.correr(() => staff.estadoUtilizador(u.id!, { estado: 'Bloqueado', motivo: 'Bloqueado pelo Gestor' }), recarregar)}>Bloquear</button>
            : <button className="botao-texto" disabled={a.ocupado} onClick={() => a.correr(() => staff.estadoUtilizador(u.id!, { estado: 'Activo', motivo: 'Reactivado pelo Gestor' }), recarregar)}>Reactivar</button>}</td></tr>)}
      </tbody></table></div>}
    </ListaPaginada>
    <Cabecalho titulo="Convidar membro da equipa" />
    <div className="pilha">
      <label className="campo"><span>Nome</span><input value={novo.nomeCompleto} onChange={(e) => setNovo({ ...novo, nomeCompleto: e.target.value })} /></label>
      <label className="campo"><span>Email</span><input type="email" value={novo.email} onChange={(e) => setNovo({ ...novo, email: e.target.value })} /></label>
      <label className="campo"><span>Perfil</span><select value={novo.perfil} onChange={(e) => setNovo({ ...novo, perfil: e.target.value as PerfilUtilizador })}><option value="Operador">Operador</option><option value="Inspector">Inspector</option><option value="Gestor">Gestor</option></select></label>
      <label className="campo"><span>Palavra-passe inicial (mín. 10)</span><input type="password" autoComplete="new-password" value={novo.palavraPasse} onChange={(e) => setNovo({ ...novo, palavraPasse: e.target.value })} /></label>
      <button className="botao" disabled={a.ocupado || !novo.email || !novo.nomeCompleto || novo.palavraPasse.length < 10} onClick={() => a.correr(() => staff.criarUtilizador(novo), () => setNovo({ email: '', nomeCompleto: '', perfil: 'Operador', palavraPasse: '' }))}>Criar conta</button>
      <Erro texto={a.erro} />
    </div>
  </Bloco>
}
