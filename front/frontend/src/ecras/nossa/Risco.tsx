/** N15 risco por localização (Anexo A.2) e acumulação de capital por célula e região (A.4). */
import { useState } from 'react'
import { regras } from '../../api/servicos'
import type { AcumulacaoLinhaResponse, EstadoLocalizacao } from '../../api/openapi-tipos'
import { usePedido } from '../../hooks/usePedido'
import { Conteudo, Vazio } from '../../componentes/Estados'
import { contemTexto } from '../../dominio/busca'
import { ListaFiltrada, opcoesDe } from './comum'
import { aoa, Bloco, Cabecalho, Etiqueta, Metricas, mm, numero, percentagem, type Cartao } from '../kit'

const ESTADOS: [EstadoLocalizacao, string][] = [['Vendavel', 'Vendável'], ['AcimaTaxaMaxima', 'Acima do máximo'], ['RevisaoTecnica', 'Revisão técnica'], ['DadosInsuficientes', 'Dados insuficientes']]
/** Códigos que a Etiqueta já sabe colorir. */
const TOM: Record<EstadoLocalizacao, string> = { Vendavel: 'Valida', AcimaTaxaMaxima: 'Pendente', RevisaoTecnica: 'Bloqueada', DadosInsuficientes: 'SemDados' }

const CARTAO: Record<EstadoLocalizacao, Pick<Cartao, 'icone' | 'tom'>> = {
  Vendavel: { icone: 'certo', tom: 'folha' }, AcimaTaxaMaxima: { icone: 'aviso', tom: 'ambar' },
  RevisaoTecnica: { icone: 'lupa', tom: 'violeta' }, DadosInsuficientes: { icone: 'grafico', tom: 'coral' },
}

export function Risco() {
  const r = usePedido((s) => regras.risco({ signal: s }), [])
  const a = usePedido((s) => regras.acumulacao({ signal: s }), [])
  const [estado, setEstado] = useState('')
  const [texto, setTexto] = useState('')
  const [provincia, setProvincia] = useState('')
  return (
    <div className="pilha-g">
      <Conteudo pedido={r} vazio={(x) => !x.localizacoes?.length ? <Vazio titulo="Sem localizações avaliadas">As séries do INAMET importam-se no arranque da API. Também pode simular um seguro numa célula.</Vazio> : null}>{(x) => {
        const todas = x.localizacoes ?? []
        return <>
          <Metricas itens={ESTADOS.map(([c, nome]) => ({ rotulo: nome, ...CARTAO[c], valor: numero(todas.filter((l) => l.estado === c).length) }))} />
          <Bloco>
<<<<<<< HEAD
            <Cabecalho kicker="RISCO" titulo="Indicadores por localização" accoes={<label className="campo"><span>Estado</span><select value={estado} onChange={(e) => setEstado(e.target.value as EstadoLocalizacao | '')}><option value="">Todos</option>{ESTADOS.map(([c, nome]) => <option key={c} value={c}>{nome}</option>)}</select></label>}>
              Indicadores do Milho. Taxa comercial máxima: {x.taxaMaximaPct} % do capital. Em revisão técnica a venda está bloqueada.
            </Cabecalho>
            <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Localização</th><th>Província</th><th className="num">Normal</th><th className="num" title="Perda esperada">PE</th><th className="num" title="Desvio-padrão">σ</th><th className="num">Frequência</th><th className="num">Anos</th><th className="num">Pior ano</th><th className="num">λ</th><th className="num">Taxa comercial</th><th>Estado</th></tr></thead><tbody>
              {linhas.map((l) => <tr key={l.codigo}><td><strong>{l.nome ?? l.codigo}</strong> {l.tipo === 'Estacao' && <MarcaEstacao virtual={l.virtual} />}{l.nota && <><br /><small className="secundario">{l.nota}</small></>}</td><td>{l.provinciaNome}</td><td className="num">{l.normalMm != null ? mm(l.normalMm) : '—'}</td><td className="num">{l.perdaEsperada != null ? percentagem(l.perdaEsperada) : '—'}</td><td className="num">{l.desvioPadrao != null ? percentagem(l.desvioPadrao) : '—'}</td><td className="num">{l.frequencia != null ? percentagem(l.frequencia) : '—'}</td><td className="num">{l.anos}</td><td className="num">{l.piorAno ?? '—'}</td><td className="num">{(l.lambda ?? 0).toLocaleString('pt-PT', { minimumFractionDigits: 2 })}</td><td className="num">{l.taxaComercialPct != null ? `${l.taxaComercialPct.toLocaleString('pt-PT', { maximumFractionDigits: 1 })} %` : '—'}</td><td><Etiqueta estado={l.estado && TOM[l.estado]} nome={l.estadoNome} /></td></tr>)}
            </tbody></table></div>
=======
            <Cabecalho kicker="RISCO" titulo="Indicadores por localização">
              Milho. Taxa comercial máxima: {x.taxaMaximaPct} % do capital. Em revisão técnica a venda está bloqueada.
            </Cabecalho>
            <ListaFiltrada rotulo="Pesquisar por localização ou nota" texto={texto} onTexto={setTexto} total={todas.length} singular="localização" pluralNome="localizações"
              filtros={[
                { nome: 'Filtrar por estado', todos: 'Todos os estados', valor: estado, opcoes: ESTADOS.map(([valor, nome]) => ({ valor, nome })), onMudar: setEstado },
                { nome: 'Filtrar por província', todos: 'Todas as províncias', valor: provincia, opcoes: opcoesDe(todas.map((l) => l.provinciaNome)), onMudar: setProvincia },
              ]}
              itens={todas.filter((l) => (!estado || l.estado === estado) && (!provincia || l.provinciaNome === provincia) && contemTexto(texto, [l.nome, l.codigo, l.provinciaNome, l.nota]))}>
            {(visiveis) => <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Localização</th><th>Província</th><th className="num">Normal</th><th className="num" title="Perda esperada">PE</th><th className="num" title="Desvio-padrão">σ</th><th className="num">Frequência</th><th className="num">Anos</th><th className="num">Pior ano</th><th className="num">λ</th><th className="num">Taxa comercial</th><th>Estado</th></tr></thead><tbody>
              {visiveis.map((l) => <tr key={l.codigo}><td><strong>{l.nome ?? l.codigo}</strong>{l.nota && <><br /><small className="secundario">{l.nota}</small></>}</td><td>{l.provinciaNome}</td><td className="num">{l.normalMm != null ? mm(l.normalMm) : '—'}</td><td className="num">{l.perdaEsperada != null ? percentagem(l.perdaEsperada) : '—'}</td><td className="num">{l.desvioPadrao != null ? percentagem(l.desvioPadrao) : '—'}</td><td className="num">{l.frequencia != null ? percentagem(l.frequencia) : '—'}</td><td className="num">{l.anos}</td><td className="num">{l.piorAno ?? '—'}</td><td className="num">{(l.lambda ?? 0).toLocaleString('pt-PT', { minimumFractionDigits: 2 })}</td><td className="num">{l.taxaComercialPct != null ? `${l.taxaComercialPct.toLocaleString('pt-PT', { maximumFractionDigits: 1 })} %` : '—'}</td><td><Etiqueta estado={l.estado && TOM[l.estado]} nome={l.estadoNome} /></td></tr>)}
            </tbody></table></div>}
            </ListaFiltrada>
>>>>>>> front/ajustes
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
  const [texto, setTexto] = useState('')
  const [uso, setUso] = useState('')
  return <Bloco>
    <Cabecalho kicker="ACUMULAÇÃO DE CAPITAL" titulo={titulo}>Apólices em vigor e propostas com o prémio pedido ou pago, na próxima cobertura.</Cabecalho>
    {linhas.length === 0 ? <Vazio titulo="Ainda não há capital em risco" /> : <ListaFiltrada rotulo="Pesquisar por zona" texto={texto} onTexto={setTexto} total={linhas.length} singular="zona" pluralNome="zonas"
      filtros={[{ nome: 'Filtrar por uso do limite', todos: 'Qualquer uso do limite', valor: uso, opcoes: [{ valor: 'alto', nome: 'Uso de 80 % ou mais' }, { valor: 'normal', nome: 'Uso abaixo de 80 %' }], onMudar: setUso }]}
      itens={linhas.filter((l) => (!uso || (l.usoPct ?? 0) >= 80 === (uso === 'alto')) && contemTexto(texto, [l.nome, l.codigo]))}>{(visiveis) => <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Zona</th><th className="num">Contratos</th><th className="num">Capital</th><th className="num">Limite</th><th>Uso</th></tr></thead><tbody>
      {visiveis.map((l) => <tr key={l.codigo}><td><strong>{l.nome}</strong></td><td className="num">{numero(l.contratos ?? 0)}</td><td className="num">{aoa(l.capital ?? 0, { casas: false })}</td><td className="num">{aoa(l.limite ?? 0, { casas: false })}</td><td><span className={`uso${(l.usoPct ?? 0) >= 80 ? ' alto' : ''}`}><i style={{ width: `${Math.min(100, l.usoPct ?? 0)}%` }} /></span> {(l.usoPct ?? 0).toLocaleString('pt-PT')} %</td></tr>)}
    </tbody></table></div>}</ListaFiltrada>}
  </Bloco>
}
