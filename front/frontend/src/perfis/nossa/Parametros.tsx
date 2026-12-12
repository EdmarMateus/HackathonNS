import { useEffect, useState } from 'react'
import { api, ApiErro } from '../../api'
import type { ImpactoParametros, ParametrosProduto, Produto, VersaoProduto } from '../../api/tipos'
import { validarParametros } from '../../dominio/parametros'
import { Conteudo, NaoDisponivel } from '../../componentes/Estados'
import { Icone } from '../../componentes/Icone'
import { lerNumero } from '../../componentes/Campo'
import { usePedido } from '../../hooks/usePedido'
import { dadosMudaram, mostrarToast } from '../../estado/dados'
import { calcularPremio } from '../../dominio/calculadores'
import { aoa, dataHora, mm, percentagem } from '../../dominio/formato'

type Texto<T> = { [K in keyof T]: T[K] extends number ? string : T[K] extends object[] ? { [J in keyof T[K][number]]: string }[] : T[K] }

const pct = (n: number) => String(Math.round(n * 10000) / 100).replace('.', ',')
const deTexto = (t: Texto<ParametrosProduto>): ParametrosProduto => ({
  taxaPremio: lerNumero(t.taxaPremio) / 100, margemPercentual: lerNumero(t.margemPercentual) / 100, impostoPercentual: lerNumero(t.impostoPercentual) / 100,
  capitalPorHectare: lerNumero(t.capitalPorHectare), prazoAdesaoDiasAposSementeira: lerNumero(t.prazoAdesaoDiasAposSementeira),
  qualidadeMinimaDados: lerNumero(t.qualidadeMinimaDados) / 100, limiteAutorizacaoAutomatica: lerNumero(t.limiteAutorizacaoAutomatica),
  fases: t.fases.map((f) => ({ nome: f.nome, diaInicio: lerNumero(f.diaInicio) - 1, diaFim: lerNumero(f.diaFim) - 1, pesoCapital: lerNumero(f.pesoCapital) / 100, gatilhoMm: lerNumero(f.gatilhoMm), saidaMm: lerNumero(f.saidaMm) })),
})
const paraTexto = (p: ParametrosProduto): Texto<ParametrosProduto> => ({
  taxaPremio: pct(p.taxaPremio), margemPercentual: pct(p.margemPercentual), impostoPercentual: pct(p.impostoPercentual), capitalPorHectare: String(p.capitalPorHectare),
  prazoAdesaoDiasAposSementeira: String(p.prazoAdesaoDiasAposSementeira), qualidadeMinimaDados: pct(p.qualidadeMinimaDados), limiteAutorizacaoAutomatica: String(p.limiteAutorizacaoAutomatica),
  fases: p.fases.map((f) => ({ nome: f.nome, diaInicio: String(f.diaInicio + 1), diaFim: String(f.diaFim + 1), pesoCapital: pct(f.pesoCapital), gatilhoMm: String(f.gatilhoMm), saidaMm: String(f.saidaMm) })),
})

/** Parâmetros sem código: editar → simular impacto → publicar nova versão com motivo. */
export function Parametros() {
  const produtos = usePedido<Produto[]>((signal) => api.produtos({ signal }), [])
  const produto = produtos.dados?.[0]
  const versoes = usePedido<VersaoProduto[]>(produto ? (signal) => api.versoesProduto(produto.id, { signal }) : null, [produto?.id])
  if (!api.disponivel('parametros')) return (
    <div className="pilha-g"><h1>Produtos e parâmetros</h1>
      <Conteudo pedido={produtos}>{(l) => <section className="bloco">{l.map((p) => <p key={p.id}><strong>{p.nome}</strong>: taxa {percentagem(p.taxaPremio)}, margem {percentagem(p.margemPercentual)}, imposto {percentagem(p.impostoPercentual)}, {aoa(p.capitalPorHectare, { casas: false })}/ha; {p.fases.map((f) => `${f.nome}: gatilho ${mm(f.gatilhoMm)}, saída ${mm(f.saidaMm)}, peso ${percentagem(f.pesoCapital)}`).join('; ')}</p>)}</section>}</Conteudo>
      <NaoDisponivel funcao="A edição de versões de parâmetros" /></div>
  )
  return (
    <div className="pilha-g">
      <header className="pilha"><h1>Produtos e parâmetros</h1><p className="secundario">Mudar um parâmetro não precisa de código: edite, veja o impacto e publique uma nova versão.</p></header>
      <Conteudo pedido={versoes} vazio={(l) => (l.length === 0 ? <p>Sem versões.</p> : null)}>
        {(l) => <Editor key={l[0].versao} produtoId={produto!.id} produtoNome={produto!.nome} actual={l.find((v) => v.activa) ?? l[0]} versoes={l} />}
      </Conteudo>
    </div>
  )
}

function Editor({ produtoId, produtoNome, actual, versoes }: { produtoId: string; produtoNome: string; actual: VersaoProduto; versoes: VersaoProduto[] }) {
  const [t, setT] = useState(() => paraTexto(actual.parametros))
  const [motivo, setMotivo] = useState('')
  const [impacto, setImpacto] = useState<ImpactoParametros | null>(null)
  const [aSimular, setASimular] = useState(false)
  const [erro, setErro] = useState('')
  const [aPublicar, setAPublicar] = useState(false)
  const p = deTexto(t)
  const erros = validarParametros(p)
  const chave = JSON.stringify(p)
  const mudou = chave !== JSON.stringify(actual.parametros)

  // "Simular impacto" automático, com debounce de 600 ms.
  useEffect(() => {
    if (erros.length) return
    const c = new AbortController()
    const h = window.setTimeout(() => {
      setASimular(true)
      api.simularImpacto(produtoId, JSON.parse(chave), { signal: c.signal }).then(setImpacto).catch(() => {}).finally(() => setASimular(false))
    }, 600)
    return () => { window.clearTimeout(h); c.abort() }
  }, [chave, produtoId, erros.length])

  async function publicar() {
    if (!motivo.trim()) { setErro('Indique o motivo: fica no histórico e na auditoria.'); return }
    if (!window.confirm(`Publicar a versão ${versoes.length + 1} de "${produtoNome}"? Aplica-se a novos pedidos e às regras de operação.`)) return
    setAPublicar(true); setErro('')
    try { await api.publicarVersao(produtoId, p, motivo.trim()); setMotivo(''); dadosMudaram(); mostrarToast({ titulo: `Versão ${versoes.length + 1} publicada`, tom: 'folha' }) } catch (x) { setErro(x instanceof ApiErro ? x.message : 'Não foi publicada. Os valores continuam no formulário.') } finally { setAPublicar(false) }
  }

  const campo = (k: keyof Omit<Texto<ParametrosProduto>, 'fases'>, rotulo: string, sufixo: string, ajuda?: string) => (
    <div className="campo"><label htmlFor={`p-${k}`}>{rotulo}</label><div className="campo-caixa"><input id={`p-${k}`} inputMode="decimal" value={t[k]} onChange={(e) => setT({ ...t, [k]: e.target.value })} /><span className="campo-adorno">{sufixo}</span></div>{ajuda && <p className="campo-ajuda">{ajuda}</p>}</div>
  )
  const exemplo = calcularPremio(500_000, { taxa: p.taxaPremio, margemPercentual: p.margemPercentual, impostoPercentual: p.impostoPercentual })

  return (
    <div className="pilha-g">
      <section className="bloco pilha" aria-labelledby="t-ed">
        <h2 id="t-ed">{produtoNome} · a editar a partir da versão {actual.versao}</h2>
        <div className="grelha-campos">
          {campo('taxaPremio', 'Taxa de prémio', '%')}
          {campo('margemPercentual', 'Margem', '%')}
          {campo('impostoPercentual', 'Imposto', '%')}
          {campo('capitalPorHectare', 'Capital por hectare', 'AOA')}
          {campo('prazoAdesaoDiasAposSementeira', 'Prazo de adesão após sementeira', 'dias')}
          {campo('qualidadeMinimaDados', 'Mínimo de dias com dados', '%', 'Abaixo disto a decisão fica suspensa.')}
          {campo('limiteAutorizacaoAutomatica', 'Limite de autorização automática', 'AOA', 'Indemnizações acima disto vão para a fila de casos.')}
        </div>
        <div className="tabela-rolar" role="region" aria-label="Fases (desloque para o lado)" tabIndex={0}>
          <table className="tabela tabela-edicao">
            <thead><tr><th scope="col">Fase</th><th scope="col">Do dia</th><th scope="col">Ao dia</th><th scope="col">Peso (%)</th><th scope="col">Gatilho (mm)</th><th scope="col">Saída (mm)</th></tr></thead>
            <tbody>{t.fases.map((f, i) => (
              <tr key={i}><th scope="row">{f.nome}</th>
                {(['diaInicio', 'diaFim', 'pesoCapital', 'gatilhoMm', 'saidaMm'] as const).map((k) => <td key={k}><input aria-label={`${f.nome}: ${k}`} inputMode="decimal" value={f[k]} onChange={(e) => setT({ ...t, fases: t.fases.map((x, j) => (j === i ? { ...x, [k]: e.target.value } : x)) })} /></td>)}
              </tr>
            ))}</tbody>
          </table>
        </div>
        <div aria-live="polite">{erros.length > 0 ? <ul className="erros-lista">{erros.map((e) => <li key={e}><Icone nome="aviso" tamanho={16} /> {e}</li>)}</ul> : <p className="ok-texto"><Icone nome="certo" tamanho={16} /> Parâmetros válidos. Prémio de exemplo (capital 500 000): <strong className="valor">{aoa(exemplo.total)}</strong></p>}</div>
      </section>

      <section className="bloco pilha" aria-labelledby="t-imp" aria-busy={aSimular}>
        <h2 id="t-imp">Impacto {aSimular && <span className="secundario pequeno">· a simular…</span>}</h2>
        {impacto ? (
          <>
            <p className="aviso-texto"><Icone nome="info" tamanho={16} /> {impacto.aviso}</p>
            <table className="tabela">
              <thead><tr><th scope="col"></th><th scope="col" className="num">Actual (v{actual.versao})</th><th scope="col" className="num">Proposto</th></tr></thead>
              <tbody>
                <tr><th scope="row">Prémio de exemplo (500 000)</th><td className="num">{aoa(impacto.premioExemploActual)}</td><td className="num">{aoa(impacto.premioExemploProposto)}</td></tr>
                {impacto.totalPremioActual != null && impacto.totalPremioProposto != null && <tr><th scope="row">Prémios da carteira</th><td className="num">{aoa(impacto.totalPremioActual)}</td><td className="num">{aoa(impacto.totalPremioProposto)}</td></tr>}
                <tr><th scope="row">Indemnizações da carteira</th><td className="num">{aoa(impacto.totalIndemnizacaoActual)}</td><td className="num">{aoa(impacto.totalIndemnizacaoProposta)}</td></tr>
              </tbody>
            </table>
            {impacto.porApolice.length > 0 && (
              <details><summary>Ver por apólice ({impacto.porApolice.length})</summary>
                <div className="tabela-rolar" role="region" aria-label="Impacto por apólice" tabIndex={0}>
                  <table className="tabela"><thead><tr><th scope="col">Apólice</th><th scope="col" className="num">Prémio actual</th><th scope="col" className="num">Prémio proposto</th><th scope="col" className="num">Indemnização actual</th><th scope="col" className="num">Indemnização proposta</th></tr></thead>
                    <tbody>{impacto.porApolice.map((x) => <tr key={x.apoliceId}><td>{x.numero}</td><td className="num">{x.premioActual != null ? aoa(x.premioActual) : 'mantém'}</td><td className="num">{x.premioProposto != null ? aoa(x.premioProposto) : 'mantém'}</td><td className="num">{aoa(x.indemnizacaoActual)}</td><td className="num">{aoa(x.indemnizacaoProposta)}</td></tr>)}</tbody></table>
                </div>
              </details>
            )}
          </>
        ) : <p className="secundario">{erros.length ? 'Corrija os parâmetros para ver o impacto.' : 'A calcular o impacto…'}</p>}
      </section>

      <section className="bloco pilha" aria-labelledby="t-pub">
        <h2 id="t-pub">Publicar nova versão</h2>
        <div className="campo"><label htmlFor="motivo-v">Motivo da mudança</label><div className="campo-caixa"><textarea id="motivo-v" rows={2} value={motivo} onChange={(e) => setMotivo(e.target.value)} /></div><p className="campo-ajuda">Obrigatório. Fica no histórico e na auditoria.</p></div>
        {erro && <p className="erro-texto" role="alert">{erro}</p>}
        <button className="botao" disabled={!mudou || erros.length > 0 || aPublicar} onClick={publicar}>{aPublicar ? 'A publicar…' : 'Publicar nova versão'}</button>
        {!mudou && <p className="secundario pequeno">Altere algum parâmetro para poder publicar.</p>}
      </section>

      <section className="bloco" aria-labelledby="t-hist">
        <h2 id="t-hist">Histórico de versões</h2>
        <table className="tabela">
          <thead><tr><th scope="col">Versão</th><th scope="col">Publicada</th><th scope="col">Por</th><th scope="col">Motivo</th><th scope="col">Resumo</th></tr></thead>
          <tbody>{versoes.map((v) => <tr key={v.versao}><td>v{v.versao}{v.activa ? ' (activa)' : ''}</td><td>{dataHora(v.publicadaEm)}</td><td>{v.publicadaPor}</td><td>{v.motivo}</td><td className="pequeno">taxa {percentagem(v.parametros.taxaPremio)} · limite {aoa(v.parametros.limiteAutorizacaoAutomatica, { casas: false })} · {v.parametros.fases.map((f) => `${mm(f.gatilhoMm)}/${mm(f.saidaMm)}`).join(', ')}</td></tr>)}</tbody>
        </table>
      </section>
    </div>
  )
}
