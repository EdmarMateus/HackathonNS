/** N05 regras e aprovações: parâmetros actuariais (versões, estado, justificação) e nova versão de produto. */
import { useState } from 'react'
import { regras } from '../../api/servicos'
import type { EstadoParametro, OrigemParametro, ParametroActuarialResponse, ProdutoResponse } from '../../api/openapi-tipos'
import { usePedido } from '../../hooks/usePedido'
import { Conteudo, Vazio } from '../../componentes/Estados'
import { temPermissao, useSessao } from '../../estado/sessao'
import { dadosMudaram } from '../../estado/dados'
import { aoa, Bloco, Cabecalho, Campos, data, dataHora, Etiqueta, EtiquetaIlustrativa, mensagemDeErro, Metricas, numero, Separadores } from '../kit'

const ESTADOS: EstadoParametro[] = ['Ilustrativo', 'Provisorio', 'Calibrado', 'Oficial']
const ORIGENS: OrigemParametro[] = ['NOSSA', 'INAMET', 'Backtest', 'Literatura', 'EquipaCadeLabs']

export function RegrasAprovacoes() {
  const [aba, setAba] = useState<'parametros' | 'produtos'>('parametros')
  return (
    <div className="pilha-g">
      <Separadores abas={[['parametros', 'Parâmetros actuariais'], ['produtos', 'Versões de produto']]} activa={aba} onMudar={setAba} />
      {aba === 'parametros' ? <Parametros /> : <VersoesProduto />}
    </div>
  )
}

function Parametros() {
  const [estado, setEstado] = useState('')
  const resumo = usePedido((s) => regras.pendentesResumo({ signal: s }), [])
  const lista = usePedido((s) => regras.parametros({ estado: estado || undefined }, { signal: s }), [estado])
  const [aberto, setAberto] = useState('')
  return <>
    <Conteudo pedido={resumo}>{(r) => <Metricas itens={[
      { rotulo: 'Por oficializar', valor: numero(r.total ?? 0), nota: Object.entries(r.porEstado ?? {}).map(([k, v]) => `${k} ${v}`).join(' · ') },
      { rotulo: 'Sem justificação', valor: numero(r.semJustificacao ?? 0) },
      { rotulo: 'Sem fonte', valor: numero(r.semFonte ?? 0) },
    ]} />}</Conteudo>
    <Bloco>
      <Cabecalho kicker="PARÂMETROS" titulo="Parâmetros actuariais" accoes={<label className="campo"><span>Estado</span><select value={estado} onChange={(e) => setEstado(e.target.value)}><option value="">Todos</option>{ESTADOS.map((x) => <option key={x}>{x}</option>)}</select></label>}>
        Sem valores por omissão: cada parâmetro tem origem, justificação e estado. Os que estão em Ilustrativo levam a etiqueta “valores ilustrativos”.
      </Cabecalho>
      <Conteudo pedido={lista} vazio={(l) => l.length === 0 ? <Vazio titulo="Sem parâmetros neste estado" /> : null}>
        {(l) => <div className="pilha">{l.map((p) => <article key={p.id} className="bloco">
          <Cabecalho kicker={p.codigo ?? undefined} titulo={`${numero(p.valor ?? 0)} ${p.unidade ?? ''}`} accoes={<span className="linha"><Etiqueta estado={p.estado} /><EtiquetaIlustrativa estado={p.estado} /></span>}>{p.descricao} · {p.escopo}{p.escopoId ? ` ${p.escopoId}` : ''} · v{p.versao}</Cabecalho>
          <Campos itens={[['Origem', `${p.origemTipo ?? '—'}${p.origem ? ` · ${p.origem}` : ''}`], ['Justificação', p.justificacao ?? 'Em falta'], ['Válido', `${data(p.validoDe)}${p.validoAte ? ` a ${data(p.validoAte)}` : ''}`], ['Aprovado por', p.aprovadoPor ?? '—']]} />
          <button className="botao-texto" onClick={() => setAberto(aberto === p.codigo ? '' : p.codigo!)}>{aberto === p.codigo ? 'Fechar' : 'Versões e alterar'}</button>
          {aberto === p.codigo && <ParametroDetalhe p={p} onMudou={() => { lista.recarregar(); resumo.recarregar() }} />}
        </article>)}</div>}
      </Conteudo>
    </Bloco>
  </>
}

function ParametroDetalhe({ p, onMudou }: { p: ParametroActuarialResponse; onMudou: () => void }) {
  const s = useSessao()
  const versoes = usePedido((sig) => regras.versoesParametro(p.codigo!, { signal: sig }), [p.codigo])
  const [f, setF] = useState({ valor: String(p.valor ?? ''), estado: (p.estado ?? 'Provisorio') as EstadoParametro, origemTipo: (p.origemTipo ?? 'NOSSA') as OrigemParametro, origem: p.origem ?? '', justificacao: '', motivo: '', referenciaDocumento: p.referenciaDocumento ?? '' })
  const [erro, setErro] = useState('')
  async function gravar() {
    setErro('')
    try {
      await regras.alterarParametro(p.codigo!, { valor: Number(f.valor.replace(',', '.')), estado: f.estado, origemTipo: f.origemTipo, origem: f.origem, justificacao: f.justificacao, motivo: f.motivo, referenciaDocumento: f.referenciaDocumento || null })
      onMudou(); versoes.recarregar(); dadosMudaram()
    } catch (x) { setErro(mensagemDeErro(x)) }
  }
  return <div className="pilha">
    <Conteudo pedido={versoes}>{(l) => <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Versão</th><th className="num">Valor</th><th>Estado</th><th>Origem</th><th>Motivo</th><th>Por</th></tr></thead><tbody>
      {l.map((v) => <tr key={v.versao}><td>v{v.versao}</td><td className="num">{numero(v.valor ?? 0)} {v.unidade}</td><td><Etiqueta estado={v.estado} /></td><td>{v.origemTipo}</td><td>{v.motivo ?? v.justificacao}</td><td>{v.criadaPor}<br /><small className="secundario">{dataHora(v.criadaEm)}</small></td></tr>)}
    </tbody></table></div>}</Conteudo>
    {temPermissao(s, 'PodeConfigurar') && <div className="pilha">
      <div className="duas-colunas">
        <label className="campo"><span>Valor</span><input inputMode="decimal" value={f.valor} onChange={(e) => setF({ ...f, valor: e.target.value })} /></label>
        <label className="campo"><span>Estado</span><select value={f.estado} onChange={(e) => setF({ ...f, estado: e.target.value as EstadoParametro })}>{ESTADOS.map((x) => <option key={x}>{x}</option>)}</select></label>
        <label className="campo"><span>Origem</span><select value={f.origemTipo} onChange={(e) => setF({ ...f, origemTipo: e.target.value as OrigemParametro })}>{ORIGENS.map((x) => <option key={x}>{x}</option>)}</select></label>
        <label className="campo"><span>Fonte (documento, estudo)</span><input value={f.origem} onChange={(e) => setF({ ...f, origem: e.target.value })} /></label>
      </div>
      <label className="campo"><span>Justificação</span><textarea rows={2} value={f.justificacao} onChange={(e) => setF({ ...f, justificacao: e.target.value })} /></label>
      <label className="campo"><span>Motivo da alteração</span><input value={f.motivo} onChange={(e) => setF({ ...f, motivo: e.target.value })} /></label>
      {f.estado === 'Oficial' && <label className="campo"><span>Referência do documento de aprovação</span><input value={f.referenciaDocumento} onChange={(e) => setF({ ...f, referenciaDocumento: e.target.value })} /></label>}
      <button className="botao" disabled={!f.valor || f.justificacao.trim().length < 5 || f.motivo.trim().length < 5} onClick={gravar}>Gravar nova versão</button>
      {erro && <p className="estado estado-erro" role="alert">{erro}</p>}
    </div>}
  </div>
}

function VersoesProduto() {
  const s = useSessao()
  const produtos = usePedido((sig) => regras.produtos(false, { signal: sig }), [])
  const [id, setId] = useState('')
  const escolhido = (produtos.dados ?? []).find((p) => p.id === id) ?? produtos.dados?.[0]
  return <Conteudo pedido={produtos} vazio={(l) => l.length === 0 ? <Vazio titulo="Sem produtos activos" /> : null}>{(l) => <div className="pilha-g">
    <label className="campo"><span>Produto</span><select value={escolhido?.id ?? ''} onChange={(e) => setId(e.target.value)}>{l.map((p) => <option key={p.id} value={p.id}>{p.nome} · v{p.versao}</option>)}</select></label>
    {escolhido && <>
      <HistoricoProduto p={escolhido} />
      {temPermissao(s, 'PodeConfigurar') && <NovaVersao key={escolhido.id} p={escolhido} onPublicada={produtos.recarregar} />}
    </>}
  </div>}</Conteudo>
}

function HistoricoProduto({ p }: { p: ProdutoResponse }) {
  const v = usePedido((sig) => regras.versoes(p.produtoRaizId ?? p.id!, { signal: sig }), [p.id])
  return <Bloco>
    <Cabecalho kicker="HISTÓRICO" titulo={`${p.nome}: versões`} />
    <Conteudo pedido={v}>{(l) => <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Versão</th><th className="num">Aprovação automática até</th><th>Motivo</th><th>Por</th></tr></thead><tbody>
      {l.map((x) => <tr key={x.id}><td>v{x.versao}{x.activo && ' (activa)'}</td><td className="num">{aoa(x.limiteAutorizacaoAutomatica ?? 0, { casas: false })}</td><td>{x.motivoAlteracao}</td><td>{x.criadoPor}<br /><small className="secundario">{dataHora(x.criadoEm)}</small></td></tr>)}
    </tbody></table></div>}</Conteudo>
  </Bloco>
}

function NovaVersao({ p, onPublicada }: { p: ProdutoResponse; onPublicada: () => void }) {
  const [limite, setLimite] = useState(String(p.limiteAutorizacaoAutomatica ?? ''))
  const [motivo, setMotivo] = useState('')
  const [erro, setErro] = useState('')
  const valor = Number(limite.replace(/\s/g, '').replace(',', '.'))
  async function publicar() {
    setErro('')
    try { await regras.publicar(p.id!, { limiteAutorizacaoAutomatica: valor, motivo }); onPublicada(); dadosMudaram() } catch (x) { setErro(mensagemDeErro(x)) }
  }
  return <Bloco>
    <Cabecalho kicker="NOVA VERSÃO" titulo="Publicar nova versão do produto">O período, o custo de produção, o prémio e a tabela de indemnizações mudam-se nos parâmetros. A nova versão fotografa os que estão em vigor; as apólices emitidas não mudam.</Cabecalho>
    <label className="campo"><span>Aprovação automática até (Kz)</span><input inputMode="decimal" value={limite} onChange={(e) => setLimite(e.target.value)} /></label>
    <label className="campo"><span>Motivo da alteração</span><input value={motivo} onChange={(e) => setMotivo(e.target.value)} /></label>
    <div className="linha"><button className="botao" disabled={!limite.trim() || !Number.isFinite(valor) || valor < 0 || motivo.trim().length < 5} onClick={publicar}>Publicar nova versão</button></div>
    {erro && <p className="estado estado-erro" role="alert">{erro}</p>}
  </Bloco>
}
