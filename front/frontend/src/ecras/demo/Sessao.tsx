/** Demonstração passo a passo: numa apólice real ou numa apólice DEMO, chuva injectada, relógio e motor A.5–A.7. */
import { useState } from 'react'
import { Link } from 'react-router'
import { demo } from '../../api/servicos'
import type { DemoApoliceResponse, DemoPassoResponse } from '../../api/openapi-tipos'
import { nomeCulturaMvp } from '../../dominio/mvp'
import { Icone } from '../../componentes/Icone'
import { dadosMudaram } from '../../estado/dados'
import { usePedido } from '../../hooks/usePedido'
import { aoa, Bloco, Cabecalho, Campos, data, Etiqueta, mensagemDeErro, Metricas } from '../kit'

const num = (v?: number | null) => (v ?? 0).toLocaleString('pt-PT', { maximumFractionDigits: 1 })
const mm = (v?: number | null) => `${num(v)} mm`

export function SessaoDemo() {
  const s = usePedido((signal) => demo.sessao({ signal }), [])
  const [parcela, setParcela] = useState('')
  const [proposta, setProposta] = useState('')
  const [actual, setActual] = useState<DemoApoliceResponse | null>(null)
  const [passos, setPassos] = useState<DemoPassoResponse[]>([])
  const [aviso, setAviso] = useState<{ ok: boolean; texto: string } | null>(null)
  const [ocupado, setOcupado] = useState(false)
  const apolices = s.dados?.apolices ?? []
  const reais = s.dados?.reais ?? []
  const propostas = s.dados?.propostas ?? []
  // A última resposta é sempre a mais recente; sem nenhuma, a primeira apólice em demonstração.
  const a = actual ?? apolices[0]
  const eventos = a?.eventos ?? []

  async function fazer(f: () => Promise<DemoApoliceResponse | string>) {
    setOcupado(true)
    setAviso(null)
    try {
      const r = await f()
      if (typeof r === 'string') { setActual(null); setPassos([]); setAviso({ ok: true, texto: r }) }
      else { setActual(r); setAviso(r.mensagem ? { ok: true, texto: r.mensagem } : null) }
      dadosMudaram()
    } catch (x) { setAviso({ ok: false, texto: mensagemDeErro(x) }) } finally { setOcupado(false) }
  }
  const percorrer = () => fazer(async () => { const r = await demo.percorrer(); setPassos(r.passos ?? []); return r.apolice! })

  return <>
    <Bloco>
      <Cabecalho kicker="SIMULADO" titulo="Percorrer tudo">Cria um agricultor, uma parcela e uma apólice de demonstração e corre a seca moderada até ao pagamento e à notificação. Repetir recomeça do início.</Cabecalho>
      <button className="botao" disabled={ocupado} onClick={percorrer}><Icone nome="avancar" tamanho={18} /> {ocupado ? 'A correr…' : 'Percorrer tudo'}</button>
      {passos.length > 0 && <ol className="demo-passos">{passos.map((p) => <li key={p.titulo}><strong>{p.titulo}</strong><br />{p.detalhe}</li>)}</ol>}
    </Bloco>
    <Bloco>
      <Cabecalho kicker="SIMULADO · PASSO 1" titulo="Escolher a apólice">Uma apólice real, uma proposta que o cliente já aceitou, ou uma apólice DEMO para a campanha actual. A DEMO pode passar a janela de vendas; isso fica na auditoria.</Cabecalho>
      {s.erro && <p className="erro-texto">{s.erro}</p>}
      {propostas.length > 0 && <div className="linha">
        <label className="campo"><span>Proposta aceite pelo cliente</span><select value={proposta} onChange={(e) => setProposta(e.target.value)}>
          <option value="">Escolha a proposta</option>
          {propostas.map((p) => <option key={p.id} value={p.id}>{p.referencia} · {p.parcela} · {p.agricultor} · {nomeCulturaMvp(p.cultura)} · {p.estadoNome}</option>)}
        </select></label>
        <button className="botao" disabled={ocupado || !propostas.some((p) => p.id === proposta)} onClick={() => fazer(() => demo.concluir(proposta))}>Pagar o prémio (simulado) e emitir</button>
      </div>}
      {s.dados && !s.dados.parcelas?.length && <p>Ainda não há parcelas marcadas no mapa em províncias com culturas à venda.</p>}
      {!!s.dados?.parcelas?.length && <div className="linha">
        <label className="campo"><span>Parcela para uma apólice DEMO</span><select value={parcela} onChange={(e) => setParcela(e.target.value)}>
          <option value="">Escolha a parcela</option>
          {s.dados.parcelas.map((p) => <option key={p.id} value={p.id}>{p.nome} · {p.agricultor} · {num(p.areaHectares)} ha</option>)}
        </select></label>
        <button className="botao" disabled={ocupado || !parcela} onClick={() => fazer(() => demo.criarApolice(parcela))}>Criar apólice de demo</button>
      </div>}
      {apolices.length + reais.length > 0 && <label className="campo"><span>Apólice em demonstração</span><select value={a?.id ?? ''} disabled={ocupado} onChange={(e) => { const id = e.target.value; if (id) void fazer(() => demo.apolice(id)) }}>
        {!a && <option value="">Escolha a apólice</option>}
        {a && ![...apolices, ...reais].some((x) => x.id === a.id) && <option value={a.id}>{a.numero} · {a.parcela}</option>}
        {apolices.length > 0 && <optgroup label="Em demonstração">{apolices.map((x) => <option key={x.id} value={x.id}>{x.numero} · {x.parcela} · {x.agricultor}</option>)}</optgroup>}
        {reais.length > 0 && <optgroup label="Apólices reais">{reais.map((x) => <option key={x.id} value={x.id}>{x.numero} · {x.parcela} · {x.agricultor} · {nomeCulturaMvp(x.cultura)}</option>)}</optgroup>}
      </select></label>}
      {a && <Campos itens={[['Apólice', `${a.numero}${a.real ? ' (real)' : ''}`], ['Parcela', `${a.parcela} · ${a.agricultor}`], ['Período', `${data(a.inicio)} a ${data(a.fim)}`], ['Normal', mm(a.normalMm)], ['Chuva medida em', a.estacao], ['Capital', aoa(a.capital ?? 0)]]} />}
      {aviso && <p role="status" className={aviso.ok ? 'ok-texto' : 'erro-texto'}>{aviso.texto}</p>}
    </Bloco>
    {a && <Bloco>
      <Cabecalho kicker="PASSO 2" titulo="Injectar chuva no período">Com a distribuição diária da climatologia da estação e a fonte DEMO. Nunca entra na normal nem no prémio. Injectar outra vez apaga só o evento de demonstração anterior desta apólice.</Cabecalho>
      <div className="grade-botoes">{s.dados!.cenarios!.map((c) => <button key={c.codigo} className="botao botao-sec" disabled={ocupado} onClick={() => fazer(() => demo.injectar(a.id!, c.codigo!))}>{c.nome} (~{c.pct} %)</button>)}
        <button className="botao botao-sec" disabled={ocupado} onClick={() => fazer(() => demo.subirExcesso(a.id!))}>Excesso ligeiro que sobe a moderado</button></div>
      {a.chuva && <p><strong>{a.chuva.cenario}</strong>: {mm(a.chuva.totalMm)} em {a.chuva.dias} dias, {num(a.chuva.pctNormal)} % da normal{a.chuva.diasEmFalta ? `, ${a.chuva.diasEmFalta} dias em falta` : ''}. Fonte: {a.chuva.fonte}.</p>}
    </Bloco>}
    {a && <Bloco>
      <Cabecalho kicker="PASSO 3" titulo="Avançar o relógio e decidir">Vai para {data(a.avaliadaEm)} (fim do período e consolidação dos dados) e corre o motor do índice, da decisão e do pagamento.</Cabecalho>
      <div className="linha">
        <button className="botao" disabled={ocupado || !a.chuva || !!a.evento} onClick={() => fazer(() => demo.avancar(a.id!))}><Icone nome="relogio" tamanho={18} /> Avançar relógio</button>
        <button className="botao" disabled={ocupado || !a.porPagar} onClick={() => fazer(() => demo.pagar(a.id!))}>Pagar indemnização (simulado)</button>
        <button className="botao botao-sec" disabled={ocupado || !a.evento} onClick={() => fazer(() => demo.reenviar(a.id!))}>Reenviar o mesmo evento</button>
        <button className="botao botao-sec" disabled={ocupado || !a.chuva} onClick={() => fazer(() => demo.falhar(a.id!))}>Apagar 8 dias</button>
        <button className="botao botao-perigo" disabled={ocupado} onClick={() => fazer(async () => `${(await demo.repor()).apolicesRemovidas} apólices DEMO apagadas, com os eventos de demonstração e a chuva injectada. As apólices reais ficam.`)}>Repor demo</button>
      </div>
      {a.evento && <>
        <Metricas itens={[{ rotulo: 'Índice (I)', icone: 'grafico', tom: 'azul', valor: `${num(a.evento.indicePct)} %`, nota: `${mm(a.evento.chuvaMm)} de ${mm(a.evento.normalMm)}` }, { rotulo: 'Nível', icone: 'balanca', tom: 'ambar', valor: a.evento.nivelNome ?? 'Sem evento' },
          { rotulo: 'Montante', icone: 'moeda', tom: 'folha', valor: aoa(a.evento.valorCalculado ?? 0), nota: 'simulado' }, { rotulo: 'Decisão', icone: 'escudo', tom: 'violeta', valor: a.decisao, nota: <Etiqueta estado={a.evento.estado} nome={a.evento.estadoNome} /> }]} />
        {a.evento.estado === 'EmRevisao' && <p className="estado estado-aviso" role="status">À espera do Operador. Entre como Operador em <Link to="/nossa/eventos">Eventos</Link>, decida e depois <button type="button" className="botao-texto" disabled={ocupado} onClick={() => fazer(() => demo.apolice(a.id!))}>actualize aqui</button>.</p>}
        {eventos.length > 0 && <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Evento</th><th>Nível</th><th className="num">Já pago</th><th className="num">A pagar agora</th><th>Estado</th></tr></thead><tbody>
          {eventos.map((e) => <tr key={e.id}><td>{e.referencia}</td><td>{e.nivelNome ?? 'Sem evento'}</td><td className="num">{aoa(e.jaPago ?? 0)}</td><td className="num">{aoa(e.valorCalculado ?? 0)}</td><td><Etiqueta estado={e.estado} nome={e.estadoNome} /></td></tr>)}
        </tbody></table></div>}
        <h3>Porquê</h3><ul>{(a.porque ?? []).map((p) => <li key={p}>{p}</li>)}</ul>
        {a.notificacao && <><h3>Notificação enviada ao cliente</h3><blockquote><strong>{a.notificacao.titulo}</strong><p>{a.notificacao.mensagem}</p></blockquote></>}
      </>}
    </Bloco>}
  </>
}
