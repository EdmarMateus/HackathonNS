/** N05 regras e aprovações: parâmetros actuariais (versões, estado, justificação) e nova versão de produto com simulação de impacto. */
import { useState } from 'react'
import { regras } from '../../api/servicos'
import type { EstadoParametro, NovaVersaoProdutoRequest, OrigemParametro, ParametroActuarialResponse, ProdutoResponse, SimulacaoImpactoResponse } from '../../api/openapi-tipos'
import { usePedido } from '../../hooks/usePedido'
import { Conteudo, Vazio } from '../../componentes/Estados'
import { temPermissao, useSessao } from '../../estado/sessao'
import { dadosMudaram } from '../../estado/dados'
import { aoa, Bloco, Cabecalho, Campos, data, dataHora, Etiqueta, EtiquetaIlustrativa, mensagemDeErro, Metricas, numero, percentagem, Separadores } from '../kit'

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
    <Conteudo pedido={v}>{(l) => <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Versão</th><th className="num">Taxa</th><th className="num">Capital/ha</th><th className="num">Raio estação</th><th>Motivo</th><th>Por</th></tr></thead><tbody>
      {l.map((x) => <tr key={x.id}><td>v{x.versao}{x.activo && ' (activa)'}</td><td className="num">{percentagem(x.taxaPremio ?? 0)}</td><td className="num">{aoa(x.capitalPorHectare ?? 0, { casas: false })}</td><td className="num">{numero(x.raioMaximoEstacaoKm ?? 0)} km</td><td>{x.motivoAlteracao}</td><td>{x.criadoPor}<br /><small className="secundario">{dataHora(x.criadoEm)}</small></td></tr>)}
    </tbody></table></div>}</Conteudo>
  </Bloco>
}

function NovaVersao({ p, onPublicada }: { p: ProdutoResponse; onPublicada: () => void }) {
  const [f, setF] = useState({ taxaPremio: String(p.taxaPremio ?? ''), capitalPorHectare: String(p.capitalPorHectare ?? ''), margemPercentual: String(p.margemPercentual ?? ''), impostoPercentual: String(p.impostoPercentual ?? ''), raioMaximoEstacaoKm: String(p.raioMaximoEstacaoKm ?? ''), motivo: '' })
  const [impacto, setImpacto] = useState<SimulacaoImpactoResponse | null>(null)
  const [erro, setErro] = useState('')
  const n = (x: string) => Number(x.replace(',', '.'))
  const corpo: NovaVersaoProdutoRequest = {
    taxaPremio: n(f.taxaPremio), capitalPorHectare: n(f.capitalPorHectare), margemPercentual: n(f.margemPercentual), impostoPercentual: n(f.impostoPercentual),
    prazoAdesaoDiasAposSementeira: p.prazoAdesaoDiasAposSementeira, minimoCoberturaDadosPercentual: p.minimoCoberturaDadosPercentual, limiteAutorizacaoAutomatica: p.limiteAutorizacaoAutomatica,
    raioMaximoEstacaoKm: f.raioMaximoEstacaoKm ? n(f.raioMaximoEstacaoKm) : null,
    fases: (p.fases ?? []).map((x) => ({ nome: x.nome, diaInicio: x.diaInicio, diaFim: x.diaFim, pesoCapital: x.pesoCapital, gatilhoMm: x.gatilhoMm, saidaMm: x.saidaMm, indice: x.indice })),
    regiaoCodigo: p.regiaoCodigo, motivo: f.motivo,
  }
  async function simular() {
    setErro('')
    try { setImpacto(await regras.simularImpacto(p.id!, corpo)) } catch (x) { setErro(mensagemDeErro(x)) }
  }
  async function publicar() {
    setErro('')
    try { await regras.publicar(p.id!, corpo); setImpacto(null); onPublicada(); dadosMudaram() } catch (x) { setErro(mensagemDeErro(x)) }
  }
  const campo = (k: keyof typeof f, rotulo: string) => <label className="campo"><span>{rotulo}</span><input inputMode="decimal" value={f[k]} onChange={(e) => { setF({ ...f, [k]: e.target.value }); setImpacto(null) }} /></label>
  return <Bloco>
    <Cabecalho kicker="NOVA VERSÃO" titulo="Alterar regras do produto">Simule o impacto antes de publicar. As apólices em vigor mantêm a versão com que foram emitidas.</Cabecalho>
    <div className="duas-colunas">{campo('taxaPremio', 'Taxa de prémio (fracção, ex. 0,05)')}{campo('capitalPorHectare', 'Capital por hectare (AOA)')}{campo('margemPercentual', 'Margem (%)')}{campo('impostoPercentual', 'Imposto (%)')}{campo('raioMaximoEstacaoKm', 'Raio máximo à estação (km)')}</div>
    <label className="campo"><span>Motivo da alteração</span><input value={f.motivo} onChange={(e) => setF({ ...f, motivo: e.target.value })} /></label>
    <div className="linha"><button className="botao botao-sec" onClick={simular}>Simular impacto</button><button className="botao" disabled={!impacto?.valido || f.motivo.trim().length < 5} onClick={publicar}>Publicar nova versão</button></div>
    {impacto && <div className="pilha">
      {!impacto.valido && (impacto.erros ?? []).map((e) => <p key={e} className="estado-erro">{e}</p>)}
      {impacto.premioExemplo && <Campos itens={[['Exemplo', `${numero(impacto.premioExemplo.hectares ?? 0)} ha · capital ${aoa(impacto.premioExemplo.capital ?? 0, { casas: false })}`], ['Prémio actual', aoa(impacto.premioExemplo.actual?.total ?? 0)], ['Prémio proposto', aoa(impacto.premioExemplo.proposto?.total ?? 0)]]} />}
      {impacto.resumo && <Campos itens={[['Apólices afectadas na simulação', numero(impacto.resumo.apolices ?? 0)], ['Indemnizações actuais', aoa(impacto.resumo.totalActual ?? 0, { casas: false })], ['Indemnizações propostas', aoa(impacto.resumo.totalProposto ?? 0, { casas: false })], ['Variação', aoa(impacto.resumo.variacao ?? 0, { casas: false })]]} />}
      {impacto.aviso && <p className="secundario">{impacto.aviso}</p>}
    </div>}
    {erro && <p className="estado estado-erro" role="alert">{erro}</p>}
  </Bloco>
}
