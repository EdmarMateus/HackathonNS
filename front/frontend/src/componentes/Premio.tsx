/** Anexo A: decomposição do prémio, limites em mm e simulação histórica. Os mesmos blocos no simulador, na proposta e na apólice. */
import { GraficoColunas } from './GraficoColunas'
import type { AnoRisco, DecomposicaoPremio, LimiteApolice, RiscoResponse } from '../api/openapi-tipos'
import { aoa, mm, percentagem } from '../dominio/formato'

const pct = (v?: number) => (v ?? 0).toLocaleString('pt-PT', { maximumFractionDigits: 1 })

export function DecomposicaoDoPremio({ p }: { p: DecomposicaoPremio }) {
  const linhas: [string, string, number][] = [
    ['Prémio puro', `capital × perda esperada (${percentagem(p.perdaEsperada ?? 0)})`, p.premioPuro ?? 0],
    ['Prémio de risco', `junta ${(p.lambda ?? 0).toLocaleString('pt-PT')} × desvio-padrão (${percentagem(p.desvioPadrao ?? 0)}) para os anos maus`, p.premioRisco ?? 0],
    ['Prémio comercial', `junta gestão, distribuição e margem (${p.encargosPct ?? 0} %)`, p.premioComercial ?? 0],
  ]
  return (
    <div className="tabela-rolar"><table className="tabela premio-camadas">
      <caption className="secundario">Como se chega ao prémio</caption>
      <thead><tr><th>Camada</th><th>O que é</th><th className="num">Valor</th></tr></thead>
      <tbody>
        {linhas.map(([nome, nota, valor]) => <tr key={nome}><td><strong>{nome}</strong></td><td>{nota}</td><td className="num">{aoa(valor)}</td></tr>)}
        {(p.ajustes ?? []).map((a) => <tr key={a.codigo} className="premio-ajuste"><td><strong>Ajuste de subscrição</strong></td><td>{a.descricao}</td><td className="num">× {(a.factor ?? 1).toLocaleString('pt-PT', { minimumFractionDigits: 2 })}</td></tr>)}
        {(p.ajustes?.length ?? 0) > 0 && <tr className="premio-ajuste"><td><strong>Valor dos ajustes</strong></td><td>Soma-se ao prémio comercial; não altera a indemnização</td><td className="num">{aoa(p.valorAjustes ?? 0)}</td></tr>}
        <tr><td><strong>Prémio total</strong></td><td>{p.impostosPct ? `com impostos e taxas (${p.impostosPct} %): ${aoa(p.impostos ?? 0)}` : 'impostos e taxas: 0 (conforme legislação, por definir)'}</td><td className="num">{aoa(p.premioTotal ?? 0)}</td></tr>
      </tbody>
      <tfoot><tr><td><strong>A pagar</strong></td><td>{p.minimoAplicado ? `aplica-se o prémio mínimo de ${aoa(p.premioMinimo ?? 0)}` : `${pct(p.taxaComercialPct)} % do capital (máximo ${p.taxaMaximaPct ?? 0} %)`}</td><td className="num"><strong>{aoa(p.aPagar ?? 0)}</strong></td></tr></tfoot>
    </table></div>
  )
}

/** "Seca severa se chover menos de 270 mm." */
export function fraseLimite(l: LimiteApolice) {
  return `${l.nome} se chover ${l.tipo === 'Seca' ? 'menos' : 'mais'} de ${mm(l.limiteMm ?? 0)}`
}

export function TabelaLimites({ limites, normalMm }: { limites: LimiteApolice[]; normalMm: number }) {
  return (
    <div className="tabela-rolar"><table className="tabela">
      <caption className="secundario">Quanto recebe, conforme a chuva de todo o período (o normal são {mm(normalMm)})</caption>
      <thead><tr><th>Quando</th><th className="num">% da normal</th><th className="num">% do capital</th><th className="num">Recebe</th></tr></thead>
      <tbody>{limites.map((l) => <tr key={`${l.tipo}-${l.grau}`}><td>{fraseLimite(l)}</td><td className="num">{l.tipo === 'Seca' ? '<' : '>'} {l.limitePct} %</td><td className="num">{l.indemnizacaoPct} %</td><td className="num">{aoa(l.valorAoa ?? 0)}</td></tr>)}</tbody>
    </table></div>
  )
}

export function HistoricoRisco({ r }: { r: RiscoResponse }) {
  const excluidos = r.anosExcluidos ?? []
  // Os anos sem dados ficam no lugar deles, em branco: não são anos sem pagamento.
  const anos: (AnoRisco & { excluido?: boolean })[] = [...(r.anos ?? []), ...excluidos.map((ano) => ({ ano, excluido: true }))].sort((a, b) => (a.ano ?? 0) - (b.ano ?? 0))
  const titulo = (a: AnoRisco & { excluido?: boolean }) => a.excluido ? `${a.ano}: dados insuficientes, excluído` : `${a.ano}: ${mm(a.mm ?? 0)} (${pct(a.indicePct)} % da normal)${a.taxa ? `, receberia ${percentagem(a.taxa)} do capital` : ', não receberia'}`
  return (
    <section className="risco-historico" aria-label="Simulação com os anos passados">
      <p className="risco-frase">{r.frase}</p>
      <GraficoColunas unidade="% da normal" altura={130} maximo={Math.max(200, ...anos.map((a) => a.indicePct ?? 0))} descricao={anos.map(titulo).join('; ')}
        grupos={anos.map((a) => ({ chave: String(a.ano), titulo: titulo(a), colunas: [{ valor: a.excluido ? null : a.indicePct, classe: a.excluido ? '' : a.taxa ? 'pagou' : 'sem-pagamento' }] }))}
        inicio={String(anos[0]?.ano ?? '')} fim={String(anos[anos.length - 1]?.ano ?? '')}
        legenda={[['sem-pagamento', 'Ano sem pagamento'], ['pagou', 'Ano que teria pago'], ...(excluidos.length > 0 ? [['falta', 'Dados insuficientes'] as [string, string]] : [])]} />
      <p className="secundario pequeno">Cada coluna é uma campanha (o ano é aquele em que o período começa).</p>
      {excluidos.length > 0 && <p className="secundario pequeno">{excluidos.join(', ')}: dados insuficientes, excluído{excluidos.length > 1 ? 's' : ''} das contas (a tracejado).</p>}
    </section>
  )
}
