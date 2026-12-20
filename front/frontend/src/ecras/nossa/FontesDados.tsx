/** N08 "Fontes de dados": o que cada fonte entregou e para que serve. Só leitura. */
import { useState } from 'react'
import { dados } from '../../api/servicos'
import type { CamadaGgpnResponse, Cultura, EstacaoInametResponse, FonteExternaResponse, InametChirpsResponse } from '../../api/openapi-tipos'
import { CULTURAS_MVP } from '../../dominio/mvp'
import { usePedido } from '../../hooks/usePedido'
import { Conteudo, Vazio } from '../../componentes/Estados'
import { GraficoColunas } from '../../componentes/GraficoColunas'
import { Bloco, Cabecalho, data, dataHora, Etiqueta, MarcaEstacao, mm, Metricas, numero } from '../kit'

const NOME_PROVINCIA: Record<string, string> = { Huila: 'Huíla', CuanzaSul: 'Cuanza-Sul', IcoloEBengo: 'Icolo e Bengo' }
const decimal = (v: number) => v.toLocaleString('pt-PT', { maximumFractionDigits: 2 })
const pct = (v?: number | null) => (v == null ? '—' : `${decimal(v)} %`)

export function FontesDados() {
  const f = usePedido((s) => dados.fontesDeDados({ signal: s }), [])
  return <Conteudo pedido={f}>{(d) => <>
    <Inamet estacoes={d.inamet ?? []} />
    {(d.inamet?.length ?? 0) > 0 && <InametChirps estacoes={d.inamet!} />}
    <Ggpn camadas={d.ggpn ?? []} />
    <Externas fontes={d.externas ?? []} />
    <p className="secundario pequeno">Lido em {dataHora(d.calculadoEm)}. Este ecrã é só de leitura: as séries do INAMET entram no arranque da API.</p>
  </>}</Conteudo>
}

function Inamet({ estacoes }: { estacoes: EstacaoInametResponse[] }) {
  const virtuais = estacoes.filter((e) => e.virtual).length
  return <Bloco>
    <Cabecalho kicker="PRINCIPAL" titulo="INAMET">Só o INAMET decide o índice e o pagamento. {estacoes.length > 0 && `${estacoes.length} estações: ${estacoes.length - virtuais} medidas e ${virtuais} virtuais (série estimada).`}</Cabecalho>
    {estacoes.length === 0 ? <Vazio titulo="Ainda sem séries do INAMET">A importação corre no arranque da API e demora alguns minutos.</Vazio> : <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Estação</th><th>Província</th><th>Período</th><th className="num">Completude</th><th>Última data</th><th className="num">Registos</th></tr></thead><tbody>
      {estacoes.map((e) => <tr key={e.codigo}><td><strong>{e.nome}</strong> <MarcaEstacao virtual={e.virtual} /></td><td>{e.provinciaNome}</td><td>{data(e.inicio)} a {data(e.ultimaData)}</td><td className="num">{pct(e.completudePct)}</td><td>{data(e.ultimaData)}</td><td className="num">{numero(e.registos ?? 0)}</td></tr>)}
    </tbody></table></div>}
  </Bloco>
}

function InametChirps({ estacoes }: { estacoes: EstacaoInametResponse[] }) {
  const [estacao, setEstacao] = useState(estacoes[0].codigo ?? '')
  const [cultura, setCultura] = useState<Cultura>('Milho')
  const c = usePedido((s) => dados.inametChirps(estacao, cultura, { signal: s }), [estacao, cultura])
  return <Bloco>
    <Cabecalho kicker="COMPARAÇÃO" titulo="INAMET × CHIRPS">Chuva acumulada no período de cobertura de cada ano, na estação e na célula de satélite do mesmo sítio.</Cabecalho>
    <div className="linha">
      <label className="campo"><span>Estação</span><select value={estacao} onChange={(e) => setEstacao(e.target.value)}>{estacoes.map((e) => <option key={e.codigo} value={e.codigo ?? ''}>{e.nome} · {e.provinciaNome}</option>)}</select></label>
      <label className="campo"><span>Período da cultura</span><select value={cultura} onChange={(e) => setCultura(e.target.value as Cultura)}>{CULTURAS_MVP.map((x) => <option key={x.codigo} value={x.codigo}>{x.nome}</option>)}</select></label>
    </div>
    <Conteudo pedido={c}>{(d) => <Comparacao d={d} />}</Conteudo>
  </Bloco>
}

function Comparacao({ d }: { d: InametChirpsResponse }) {
  const anos = d.anos ?? []
  const valor = (v?: number | null) => (v == null ? 'sem dados suficientes' : mm(v))
  return <>
    <Metricas itens={[
      { rotulo: 'PE com INAMET', valor: pct(d.peInametPct), nota: 'perda esperada, % do capital' },
      { rotulo: 'PE com CHIRPS', valor: pct(d.peChirpsPct), nota: 'perda esperada, % do capital' },
      { rotulo: 'Diferença de PE', valor: pct(d.diferencaPePct), nota: `máximo ${pct(d.diferencaPeMaxPct)}` },
    ]} />
    <GraficoColunas unidade="mm" altura={220} larguraMinima={anos.length * 18}
      descricao={`Chuva acumulada por ano em ${d.nome}, INAMET e CHIRPS, de ${anos[0]?.ano} a ${anos[anos.length - 1]?.ano}. Os valores estão na tabela a seguir.`}
      grupos={anos.map((a, i) => ({ chave: String(a.ano), rotulo: i % 5 === 0 ? String(a.ano) : '', titulo: `${a.ano}: INAMET ${valor(a.inametMm)}; CHIRPS ${valor(a.chirpsMm)}`, colunas: [{ valor: a.inametMm, classe: 'serie-inamet' }, { valor: a.chirpsMm, classe: 'serie-chirps' }] }))}
      legenda={[['serie-inamet', 'INAMET'], ['serie-chirps', 'CHIRPS'], ...(anos.some((a) => a.inametMm == null || a.chirpsMm == null) ? [['falta', 'Dados insuficientes nesse ano'] as [string, string]] : [])]} />
    <p className="secundario pequeno"><Etiqueta estado={d.estado === 'Consistentes' ? 'Valida' : d.estado === 'Divergentes' ? 'Bloqueada' : 'SemDados'} nome={d.estado === 'SemComparacao' ? 'Sem comparação' : d.estado} /> {d.texto} O ano é aquele em que o período começa.</p>
    <details className="apolice-condicoes"><summary>Ver os valores por ano</summary><div className="tabela-rolar"><table className="tabela"><thead><tr><th>Ano</th><th className="num">INAMET (mm)</th><th className="num">CHIRPS (mm)</th></tr></thead><tbody>
      {anos.map((a) => <tr key={a.ano}><td>{a.ano}</td><td className="num">{a.inametMm == null ? '—' : decimal(a.inametMm)}</td><td className="num">{a.chirpsMm == null ? '—' : decimal(a.chirpsMm)}</td></tr>)}
    </tbody></table></div></details>
  </>
}

function Ggpn({ camadas }: { camadas: CamadaGgpnResponse[] }) {
  return <Bloco>
    <Cabecalho kicker="CONFIRMAÇÃO" titulo="GGPN">Confirma o evento e o terreno. Não altera o valor a pagar.</Cabecalho>
    {camadas.length === 0 ? <Vazio titulo="Sem camadas do GGPN" /> : <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Camada</th><th>Para que serve</th><th>Cobertura</th><th>Versão</th></tr></thead><tbody>
      {camadas.map((c) => <tr key={c.codigo}><td><strong>{c.nome}</strong>{c.nota && <><br /><small className="secundario">{c.nota}</small></>}</td><td>{c.uso}</td><td>{(c.cobertura ?? []).map((x) => <div key={x.provincia}>{NOME_PROVINCIA[x.provincia ?? ''] ?? x.provincia}: {decimal(x.valor ?? 0)} {x.unidade}</div>)}</td><td title={(c.ficheiros ?? []).map((x) => `${x.nome}: ${x.sha256}`).join('\n')}><code>{c.versao}</code></td></tr>)}
    </tbody></table></div>}
  </Bloco>
}

function Externas({ fontes }: { fontes: FonteExternaResponse[] }) {
  return <Bloco>
    <Cabecalho kicker="APOIO" titulo="CHIRPS e ERA5">Nunca substituem a decisão do INAMET.</Cabecalho>
    <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Fonte</th><th>Papel</th><th>Estado</th><th>Para que serve</th><th>Última extracção</th></tr></thead><tbody>
      {fontes.map((f) => { const ligado = f.estado === 'Ligado'; return <tr key={f.codigo}><td><strong>{f.nome}</strong>{f.serie && <><br /><small className="secundario">{f.serie}</small></>}</td><td>{f.papel}</td><td><Etiqueta estado={ligado ? 'Valida' : 'SemDados'} nome={ligado ? 'Ligado' : 'Previsto'} /><br /><small className="secundario">{f.detalhe}</small></td><td>{f.paraQueServe}</td><td>{f.ultimaExtraccao ? dataHora(f.ultimaExtraccao) : 'Nenhuma'}</td></tr> })}
    </tbody></table></div>
  </Bloco>
}
