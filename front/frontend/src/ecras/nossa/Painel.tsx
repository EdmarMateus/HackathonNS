/** N01 visão geral (resumo, evolução, distribuição, fila de trabalho) e N03 distribuição por província (21). */
import { useState } from 'react'
import { Link, useNavigate } from 'react-router'
import { staff } from '../../api/servicos'
import type { DistribuicaoProvinciaResponse } from '../../api/openapi-tipos'
import { usePedido } from '../../hooks/usePedido'
import { Conteudo, Vazio } from '../../componentes/Estados'
import { Icone } from '../../componentes/Icone'
import { aoa, Bloco, Cabecalho, dataHora, Etiqueta, ListaPaginada, mensagemDeErro, Metricas, numero, percentagem, plural } from '../kit'

const variacao = (v?: number | null) => (v == null ? 'sem comparação' : `${v >= 0 ? '+' : ''}${percentagem(v / 100)} face ao mês anterior`)

export function VisaoGeral() {
  const resumo = usePedido((s) => staff.resumo({}, { signal: s }), [])
  const evolucao = usePedido((s) => staff.evolucao(12, {}, { signal: s }), [])
  return (
    <div className="pilha-g">
      <Pesquisa />
      <Conteudo pedido={resumo}>{(r) => <Metricas itens={[
        { rotulo: 'Agricultores', valor: numero(r.agricultores?.total ?? 0), nota: variacao(r.agricultores?.variacaoPct) },
        { rotulo: 'Fazendas', valor: numero(r.fazendas?.total ?? 0), nota: `em ${plural(r.fazendas?.provincias ?? 0, 'província', 'províncias')}` },
        { rotulo: 'Apólices activas', valor: numero(r.apolicesActivas?.total ?? 0), nota: `${percentagem((r.apolicesActivas?.pctCarteira ?? 0) / 100)} da carteira` },
        { rotulo: 'Prémios emitidos', valor: aoa(r.premios?.emitido ?? 0, { casas: false }), nota: `${aoa(r.premios?.recebido ?? 0, { casas: false })} confirmados (${percentagem((r.premios?.pctConfirmado ?? 0) / 100)})` },
        { rotulo: 'Indemnizações calculadas', valor: aoa(r.indemnizacoes?.total ?? 0, { casas: false }), nota: plural(r.indemnizacoes?.pagamentos ?? 0, 'pagamento', 'pagamentos') },
        { rotulo: 'Pedidos pendentes', valor: numero(r.pedidosPendentes?.total ?? 0), nota: plural(r.pedidosPendentes?.prioritarios ?? 0, 'prioritário', 'prioritários') },
      ]} />}</Conteudo>
      <div className="duas-colunas">
        <Bloco>
          <Cabecalho kicker="FILA DE TRABALHO" titulo="O que precisa de si" accoes={<Link to="/nossa/casos" className="botao-texto">Casos e triagem <Icone nome="avancar" /></Link>} />
          <ListaPaginada carregar={(p, t, s) => staff.fila(p, t, {}, { signal: s })} tamanho={8} singular="item" pluralNome="itens" vazio={{ titulo: 'Fila vazia', texto: 'Nada por tratar neste momento.' }}>
            {(itens) => <ol className="pilha">{itens.map((i) => <li key={`${i.tipo}-${i.referencia}`} className="linha"><Etiqueta estado={i.prioridade} nome={i.prioridadeNome} /><span><strong>{i.referencia}</strong> · {i.tipo} · {i.assunto}<br /><small className="secundario">{i.clienteOuAmbito}{i.prazo && ` · prazo ${dataHora(i.prazo)}`}</small></span><LigacaoRecurso recurso={i.rota?.recurso} id={i.rota?.id} /></li>)}</ol>}
          </ListaPaginada>
        </Bloco>
        <Bloco>
          <Cabecalho kicker="EVOLUÇÃO" titulo="Prémios por mês (12 meses)" />
          <Conteudo pedido={evolucao} vazio={(e) => !e.serie?.length ? <Vazio titulo="Sem prémios no período" /> : null}>{(e) => {
            const max = Math.max(1, ...(e.serie ?? []).map((p) => p.premiosEmitidos ?? 0))
            return <div className="pilha">
              <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Mês</th><th className="num">Emitidos</th><th className="num">Confirmados</th><th aria-hidden="true" /></tr></thead><tbody>
                {(e.serie ?? []).map((p) => <tr key={p.mes}><td>{p.mes}</td><td className="num">{aoa(p.premiosEmitidos ?? 0, { casas: false })}</td><td className="num">{aoa(p.premiosRecebidos ?? 0, { casas: false })}</td><td aria-hidden="true" style={{ width: '30%' }}><span className="barra" style={{ display: 'block', height: 8, background: 'var(--milho, #c9a227)', width: `${((p.premiosEmitidos ?? 0) / max) * 100}%` }} /></td></tr>)}
              </tbody><tfoot><tr><th>Total</th><td className="num">{aoa(e.totalEmitidos ?? 0, { casas: false })}</td><td className="num">{aoa(e.totalRecebidos ?? 0, { casas: false })}</td><td /></tr></tfoot></table></div>
            </div>
          }}</Conteudo>
        </Bloco>
      </div>
    </div>
  )
}

/** Abre o recurso da fila no ecrã certo. */
export function LigacaoRecurso({ recurso, id }: { recurso?: string | null; id?: string | null }) {
  const destino: Record<string, string> = { casos: '/nossa/casos', pagamentos: '/nossa/pagamentos', eventos: '/nossa/eventos', propostas: '/nossa/apolices', apolices: '/nossa/apolices', missoes: '/nossa/missoes', fontes: '/nossa/clima' }
  const base = recurso ? destino[recurso] : undefined
  if (!base) return null
  return <Link className="botao-texto" to={recurso === 'casos' && id ? `${base}/${id}` : base}>Abrir</Link>
}

/** Pesquisa por referência legível (PROP-, AGP-, EVT-, PR-, PAY-, MS-) via GET /referencias/{ref}. */
function Pesquisa() {
  const navegar = useNavigate()
  const [ref, setRef] = useState('')
  const [erro, setErro] = useState('')
  async function ir() {
    setErro('')
    try {
      const r = await staff.referencia(ref.trim().toUpperCase())
      const mapa: Record<string, string> = { Caso: `/nossa/casos/${r.id}`, PagamentoIndemnizacao: '/nossa/pagamentos', EventoSinistro: '/nossa/eventos', Proposta: '/nossa/apolices', Apolice: '/nossa/apolices', Missao: '/nossa/missoes' }
      navegar(mapa[r.tipo ?? ''] ?? '/nossa')
    } catch (x) { setErro(mensagemDeErro(x)) }
  }
  return <form className="linha" onSubmit={(e) => { e.preventDefault(); void ir() }} role="search">
    <label className="campo"><span>Ir para referência</span><input value={ref} onChange={(e) => setRef(e.target.value)} placeholder="AGP-2026-00001, PAY-001…" /></label>
    <button className="botao botao-sec" disabled={ref.trim().length < 5}><Icone nome="lupa" /> Abrir</button>
    {erro && <span className="estado-erro" role="alert">{erro}</span>}
  </form>
}

// ---------- N03 ----------
export function Distribuicao() {
  const d = usePedido((s) => staff.distribuicao({}, { signal: s }), [])
  const [ordem, setOrdem] = useState<keyof DistribuicaoProvinciaResponse>('capitalSegurado')
  return (
    <div className="pilha-g">
      <Conteudo pedido={d}>{(x) => {
        const linhas = [...(x.porProvincia ?? [])].sort((a, b) => Number(b[ordem] ?? 0) - Number(a[ordem] ?? 0))
        const max = Math.max(1, ...linhas.map((l) => l.capitalSegurado ?? 0))
        return <>
          <Bloco>
            <Cabecalho kicker="TERRITÓRIO" titulo={`Carteira nas ${plural(linhas.length, 'província', 'províncias')}`} accoes={
              <label className="campo"><span>Ordenar por</span><select value={ordem} onChange={(e) => setOrdem(e.target.value as keyof DistribuicaoProvinciaResponse)}><option value="capitalSegurado">Capital seguro</option><option value="apolicesActivas">Apólices activas</option><option value="agricultores">Agricultores</option><option value="indemnizacoes">Indemnizações</option></select></label>} />
            <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Província</th><th className="num">Agricultores</th><th className="num">Fazendas</th><th className="num">Área</th><th className="num">Apólices activas</th><th>Capital seguro</th><th className="num">Prémios</th><th className="num">Indemnizações</th><th className="num">Sinistralidade</th></tr></thead><tbody>
              {linhas.map((l) => <tr key={l.codigo}><td><strong>{l.nome}</strong></td><td className="num">{numero(l.agricultores ?? 0)}</td><td className="num">{numero(l.fazendas ?? 0)}</td><td className="num">{numero(l.areaHa ?? 0)} ha</td><td className="num">{numero(l.apolicesActivas ?? 0)}</td>
                <td><span className="secundario pequeno">{aoa(l.capitalSegurado ?? 0, { casas: false })}</span><span style={{ display: 'block', height: 6, background: 'var(--folha, #2e7d4f)', width: `${((l.capitalSegurado ?? 0) / max) * 100}%` }} aria-hidden="true" /></td>
                <td className="num">{aoa(l.premios ?? 0, { casas: false })}</td><td className="num">{aoa(l.indemnizacoes ?? 0, { casas: false })}</td><td className="num">{l.sinistralidadePct == null ? '—' : percentagem(l.sinistralidadePct / 100)}</td></tr>)}
            </tbody></table></div>
          </Bloco>
          <Bloco>
            <Cabecalho kicker="CULTURAS" titulo="Fazendas por cultura" />
            {(x.porCultura?.length ?? 0) === 0 ? <Vazio titulo="Sem culturas registadas" /> : <ul className="pilha">{x.porCultura!.map((c) => <li key={c.cultura} className="linha"><strong>{c.nome}</strong><span className="secundario">{plural(c.fazendas ?? 0, 'fazenda', 'fazendas')} · {percentagem((c.pct ?? 0) / 100)}</span></li>)}</ul>}
          </Bloco>
        </>
      }}</Conteudo>
    </div>
  )
}
