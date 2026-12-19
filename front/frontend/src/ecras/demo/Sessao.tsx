/** Demonstração passo a passo: apólice DEMO numa parcela marcada, chuva injectada, relógio e motor A.5–A.7. */
import { useState } from 'react'
import { demo } from '../../api/servicos'
import type { DemoApoliceResponse } from '../../api/openapi-tipos'
import { Icone } from '../../componentes/Icone'
import { dadosMudaram } from '../../estado/dados'
import { usePedido } from '../../hooks/usePedido'
import { aoa, Bloco, Cabecalho, Campos, data, Etiqueta, mensagemDeErro, Metricas } from '../kit'

const num = (v?: number | null) => (v ?? 0).toLocaleString('pt-PT', { maximumFractionDigits: 1 })
const mm = (v?: number | null) => `${num(v)} mm`

export function SessaoDemo() {
  const s = usePedido((signal) => demo.sessao({ signal }), [])
  const [parcela, setParcela] = useState('')
  const [escolhida, setEscolhida] = useState('')
  const [aviso, setAviso] = useState<{ ok: boolean; texto: string } | null>(null)
  const [ocupado, setOcupado] = useState(false)
  const apolices = s.dados?.apolices ?? []
  const a = apolices.find((x) => x.id === escolhida) ?? apolices[0]

  async function fazer(f: () => Promise<DemoApoliceResponse | string>) {
    setOcupado(true)
    setAviso(null)
    try {
      const r = await f()
      if (typeof r === 'string') setAviso({ ok: true, texto: r })
      else { setEscolhida(r.id ?? ''); setAviso({ ok: true, texto: r.mensagem ?? 'Feito.' }) }
      dadosMudaram()
    } catch (x) { setAviso({ ok: false, texto: mensagemDeErro(x) }) } finally { setOcupado(false) }
  }

  return <>
    <Bloco>
      <Cabecalho kicker="SIMULADO · PASSO 1" titulo="Apólice de demonstração">Para a campanha actual, numa parcela já marcada no mapa. Pode passar a janela de vendas; isso fica na auditoria.</Cabecalho>
      {s.erro && <p className="erro-texto">{s.erro}</p>}
      {s.dados && !s.dados.parcelas?.length && <p>Ainda não há parcelas marcadas no mapa em províncias com culturas à venda.</p>}
      {!!s.dados?.parcelas?.length && <div className="linha">
        <label className="campo"><span>Parcela</span><select value={parcela} onChange={(e) => setParcela(e.target.value)}>
          <option value="">Escolha a parcela</option>
          {s.dados.parcelas.map((p) => <option key={p.id} value={p.id}>{p.nome} · {p.agricultor} · {num(p.areaHectares)} ha</option>)}
        </select></label>
        <button className="botao" disabled={ocupado || !parcela} onClick={() => fazer(() => demo.criarApolice(parcela))}>Criar apólice de demo</button>
      </div>}
      {apolices.length > 1 && <label className="campo"><span>Apólice em demonstração</span><select value={a?.id ?? ''} onChange={(e) => setEscolhida(e.target.value)}>
        {apolices.map((x) => <option key={x.id} value={x.id}>{x.numero} · {x.parcela}</option>)}</select></label>}
      {a && <Campos itens={[['Apólice', a.numero], ['Parcela', `${a.parcela} · ${a.agricultor}`], ['Período', `${data(a.inicio)} a ${data(a.fim)}`], ['Normal', mm(a.normalMm)], ['Chuva medida em', a.estacao], ['Capital', aoa(a.capital ?? 0)]]} />}
      {aviso && <p role="status" className={aviso.ok ? 'ok-texto' : 'erro-texto'}>{aviso.texto}</p>}
    </Bloco>
    {a && <Bloco>
      <Cabecalho kicker="PASSO 2" titulo="Injectar chuva no período">Com a distribuição diária da climatologia da estação e a fonte DEMO. Nunca entra na normal nem no prémio. Injectar outra vez apaga o evento anterior desta apólice.</Cabecalho>
      <div className="grade-botoes">{s.dados!.cenarios!.map((c) => <button key={c.codigo} className="botao botao-sec" disabled={ocupado} onClick={() => fazer(() => demo.injectar(a.id!, c.codigo!))}>{c.nome} (~{c.pct} %)</button>)}</div>
      {a.chuva && <p><strong>{a.chuva.cenario}</strong>: {mm(a.chuva.totalMm)} em {a.chuva.dias} dias, {num(a.chuva.pctNormal)} % da normal{a.chuva.diasEmFalta ? `, ${a.chuva.diasEmFalta} dias em falta` : ''}. Fonte: {a.chuva.fonte}.</p>}
    </Bloco>}
    {a && <Bloco>
      <Cabecalho kicker="PASSO 3" titulo="Avançar o relógio e decidir">Vai para {data(a.avaliadaEm)} (fim do período e consolidação dos dados) e corre o motor do índice, da decisão e do pagamento.</Cabecalho>
      <div className="linha">
        <button className="botao" disabled={ocupado || !a.chuva || !!a.evento} onClick={() => fazer(() => demo.avancar(a.id!))}><Icone nome="relogio" tamanho={18} /> Avançar relógio</button>
        <button className="botao botao-sec" disabled={ocupado || !a.evento} onClick={() => fazer(() => demo.reenviar(a.id!))}>Reenviar o mesmo evento</button>
        <button className="botao botao-sec" disabled={ocupado || !a.chuva} onClick={() => fazer(() => demo.falhar(a.id!))}>Apagar 8 dias</button>
        <button className="botao botao-perigo" disabled={ocupado} onClick={() => fazer(async () => `${(await demo.repor()).apolicesRemovidas} apólices DEMO e a sua chuva apagadas.`)}>Repor demo</button>
      </div>
      {a.evento && <>
        <Metricas itens={[{ rotulo: 'Índice (I)', valor: `${num(a.evento.indicePct)} %`, nota: `${mm(a.evento.chuvaMm)} de ${mm(a.evento.normalMm)}` }, { rotulo: 'Nível', valor: a.evento.nivelNome ?? 'Sem evento' },
          { rotulo: 'Montante', valor: aoa(a.evento.valorCalculado ?? 0), nota: 'simulado' }, { rotulo: 'Decisão', valor: a.decisao, nota: <Etiqueta estado={a.evento.estado} nome={a.evento.estadoNome} /> }]} />
        <h3>Porquê</h3><ul>{(a.porque ?? []).map((p) => <li key={p}>{p}</li>)}</ul>
        {a.notificacao && <><h3>Notificação enviada ao cliente</h3><blockquote><strong>{a.notificacao.titulo}</strong><p>{a.notificacao.mensagem}</p></blockquote></>}
      </>}
    </Bloco>}
  </>
}
