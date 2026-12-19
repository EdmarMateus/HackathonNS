/** N15 risco por localização (Anexo A.2) e acumulação de capital por célula e região (A.4). */
import { useState } from 'react'
import { regras } from '../../api/servicos'
import type { AcumulacaoLinhaResponse, EstadoLocalizacao } from '../../api/openapi-tipos'
import { usePedido } from '../../hooks/usePedido'
import { Conteudo, Vazio } from '../../componentes/Estados'
import { aoa, Bloco, Cabecalho, Etiqueta, Metricas, mm, numero, percentagem, MarcaEstacao } from '../kit'

const ESTADOS: [EstadoLocalizacao, string][] = [['Vendavel', 'Vendável'], ['AcimaTaxaMaxima', 'Acima do máximo'], ['RevisaoTecnica', 'Revisão técnica'], ['DadosInsuficientes', 'Dados insuficientes']]
/** Códigos que a Etiqueta já sabe colorir. */
const TOM: Record<EstadoLocalizacao, string> = { Vendavel: 'Valida', AcimaTaxaMaxima: 'Pendente', RevisaoTecnica: 'Bloqueada', DadosInsuficientes: 'SemDados' }

export function Risco() {
  const r = usePedido((s) => regras.risco({ signal: s }), [])
  const a = usePedido((s) => regras.acumulacao({ signal: s }), [])
  const [estado, setEstado] = useState<EstadoLocalizacao | ''>('')
  return (
    <div className="pilha-g">
      <Conteudo pedido={r} vazio={(x) => !x.localizacoes?.length ? <Vazio titulo="Sem localizações avaliadas">As séries do INAMET importam-se no arranque da API. Também pode simular um seguro numa célula.</Vazio> : null}>{(x) => {
        const todas = x.localizacoes ?? []
        const linhas = todas.filter((l) => !estado || l.estado === estado)
        return <>
          <Metricas itens={ESTADOS.map(([c, nome]) => ({ rotulo: nome, valor: numero(todas.filter((l) => l.estado === c).length) }))} />
          <Bloco>
            <Cabecalho kicker="RISCO" titulo="Indicadores por localização" accoes={<label className="campo"><span>Estado</span><select value={estado} onChange={(e) => setEstado(e.target.value as EstadoLocalizacao | '')}><option value="">Todos</option>{ESTADOS.map(([c, nome]) => <option key={c} value={c}>{nome}</option>)}</select></label>}>
              Indicadores do Milho. Taxa comercial máxima: {x.taxaMaximaPct} % do capital. Em revisão técnica a venda está bloqueada.
            </Cabecalho>
            <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Localização</th><th>Província</th><th className="num">Normal</th><th className="num" title="Perda esperada">PE</th><th className="num" title="Desvio-padrão">σ</th><th className="num">Frequência</th><th className="num">Anos</th><th className="num">Pior ano</th><th className="num">λ</th><th className="num">Taxa comercial</th><th>Estado</th></tr></thead><tbody>
              {linhas.map((l) => <tr key={l.codigo}><td><strong>{l.nome ?? l.codigo}</strong> {l.tipo === 'Estacao' && <MarcaEstacao virtual={l.virtual} />}{l.nota && <><br /><small className="secundario">{l.nota}</small></>}</td><td>{l.provinciaNome}</td><td className="num">{l.normalMm != null ? mm(l.normalMm) : '—'}</td><td className="num">{l.perdaEsperada != null ? percentagem(l.perdaEsperada) : '—'}</td><td className="num">{l.desvioPadrao != null ? percentagem(l.desvioPadrao) : '—'}</td><td className="num">{l.frequencia != null ? percentagem(l.frequencia) : '—'}</td><td className="num">{l.anos}</td><td className="num">{l.piorAno ?? '—'}</td><td className="num">{(l.lambda ?? 0).toLocaleString('pt-PT', { minimumFractionDigits: 2 })}</td><td className="num">{l.taxaComercialPct != null ? `${l.taxaComercialPct.toLocaleString('pt-PT', { maximumFractionDigits: 1 })} %` : '—'}</td><td><Etiqueta estado={l.estado && TOM[l.estado]} nome={l.estadoNome} /></td></tr>)}
            </tbody></table></div>
          </Bloco>
        </>
      }}</Conteudo>
      <Conteudo pedido={a}>{(x) => <>
        <Acumulacao titulo="Por província" linhas={x.regioes ?? []} />
        <Acumulacao titulo="Por célula de 0,05°" linhas={x.celulas ?? []} />
      </>}</Conteudo>
    </div>
  )
}

function Acumulacao({ titulo, linhas }: { titulo: string; linhas: AcumulacaoLinhaResponse[] }) {
  return <Bloco>
    <Cabecalho kicker="ACUMULAÇÃO DE CAPITAL" titulo={titulo}>Apólices em vigor e propostas com o prémio pedido ou pago, na próxima cobertura.</Cabecalho>
    {linhas.length === 0 ? <Vazio titulo="Ainda não há capital em risco" /> : <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Zona</th><th className="num">Contratos</th><th className="num">Capital</th><th className="num">Limite</th><th>Uso</th></tr></thead><tbody>
      {linhas.map((l) => <tr key={l.codigo}><td><strong>{l.nome}</strong></td><td className="num">{numero(l.contratos ?? 0)}</td><td className="num">{aoa(l.capital ?? 0, { casas: false })}</td><td className="num">{aoa(l.limite ?? 0, { casas: false })}</td><td><span className={`uso${(l.usoPct ?? 0) >= 80 ? ' alto' : ''}`}><i style={{ width: `${Math.min(100, l.usoPct ?? 0)}%` }} /></span> {(l.usoPct ?? 0).toLocaleString('pt-PT')} %</td></tr>)}
    </tbody></table></div>}
  </Bloco>
}
