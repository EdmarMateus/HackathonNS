/** D01 demonstração: sempre no menu do Gestor. Quem a liga ou desliga é a API (DEMO_ENABLED), que exige também PodeConfigurar. */
import { useState } from 'react'
import { Link } from 'react-router'
import { demo } from '../../api/servicos'
import type { DemoFluxoResponse, EventoSinistroResponse } from '../../api/openapi-tipos'
import { dadosMudaram } from '../../estado/dados'
import { usePedido } from '../../hooks/usePedido'
import { aoa, Bloco, Cabecalho, Etiqueta, mensagemDeErro, mm, percentagem } from '../kit'
import { SessaoDemo } from './Sessao'

type Caso = { codigo: string; titulo: string; historia: string; desfecho: string; tom: 'ok' | 'aviso' }

const CASOS: Caso[] = [
  { codigo: 'Seca', titulo: 'Seca: paga sozinha', historia: 'Choveu cerca de metade do normal na campanha.', desfecho: 'Aprovada e paga sem o Operador', tom: 'ok' },
  { codigo: 'ExcessoChuva', titulo: 'Chuva a mais: paga a diferença', historia: 'Primeiro um excesso ligeiro, já pago. A chuva continua e o nível sobe.', desfecho: 'O segundo pagamento é só o que falta', tom: 'ok' },
  { codigo: 'SemActivacao', titulo: 'Chuva normal: não paga', historia: 'A chuva ficou dentro dos limites da apólice.', desfecho: 'Sem evento e sem indemnização', tom: 'aviso' },
  { codigo: 'EventoDuplicado', titulo: 'Pedido repetido: não paga duas vezes', historia: 'O mesmo evento é enviado outra vez depois de pago.', desfecho: 'O segundo pedido é ignorado e registado', tom: 'aviso' },
  { codigo: 'FalhaDeDados', titulo: 'Faltam dados: não paga sozinha', historia: 'A estação ficou 8 dias seguidos sem medir.', desfecho: 'Vai para o Operador decidir', tom: 'aviso' },
  { codigo: 'Divergencia', titulo: 'Fontes não concordam: não paga sozinha', historia: 'A fonte de confirmação mostra outra chuva.', desfecho: 'Vai para o Operador, com caso aberto', tom: 'aviso' },
  { codigo: 'PrejuizoAnaliseManual', titulo: 'Perdeu a colheita, mas o limite não foi atingido', historia: 'Com as leituras recebidas não havia indemnização. O agricultor reclama e a análise encontra 8 dias de leituras erradas.', desfecho: 'O Operador decide à mão e pode aprovar o pagamento', tom: 'aviso' },
]

function ResultadoEvento({ e }: { e: EventoSinistroResponse }) {
  // Um pedido repetido devolve o evento antigo: o que conta é ter sido ignorado.
  if (e.duplicado) return <p><strong>Pedido repetido.</strong> Foi ignorado e registado como duplicado. Não houve segundo pagamento.</p>
  const falhas = (e.condicoes ?? []).filter((c) => !c.cumprida)
  return <div>
    <p><Etiqueta estado={e.estado} nome={e.estadoNome} /> <strong>{e.nivelNome ?? 'Sem evento'}</strong></p>
    <p>Choveu {mm(e.chuvaMm ?? 0)} de {mm(e.normalMm ?? 0)} normais{e.indicePct != null && <> ({percentagem(e.indicePct / 100)})</>}. Indemnização: <strong>{aoa(e.valorCalculado ?? 0)}</strong>{(e.jaPago ?? 0) > 0 && <>, depois de {aoa(e.jaPago ?? 0)} já pagos</>}.</p>
    {!!e.motivos?.length && <><strong>Porquê</strong><ul>{e.motivos.map((m) => <li key={m}>{m}</li>)}</ul></>}
    {(e.valorCalculado ?? 0) > 0 && falhas.length > 0 && <><strong>O que impediu o pagamento automático</strong><ul>{falhas.map((c) => <li key={c.codigo}>{c.descricao}{c.detalhe ? `: ${c.detalhe}` : ''}</li>)}</ul></>}
  </div>
}

export function Demo() {
  const sessao = usePedido((signal) => demo.sessao({ signal }), [])
  const [resultados, setResultados] = useState<Record<string, DemoFluxoResponse | undefined>>({})
  const [aviso, setAviso] = useState<{ ok: boolean; texto: string } | null>(null)
  const [aCorrer, setACorrer] = useState('')
  async function correr(nome: string, f: () => Promise<string>) {
    setACorrer(nome)
    setAviso(null)
    try { setAviso({ ok: true, texto: await f() }); dadosMudaram() } catch (x) { setAviso({ ok: false, texto: mensagemDeErro(x) }) } finally { setACorrer('') }
  }
  const correrCaso = (c: Caso) => correr(c.codigo, async () => {
    const r = await demo.fluxo(c.codigo)
    setResultados((x) => ({ ...x, [c.codigo]: r }))
    return r.mensagem ?? `${c.titulo}. Apólice ${r.apolice?.numero ?? ''}.`
  })

  if (!sessao.dados) return <Bloco>
    <Cabecalho kicker="DEMONSTRAÇÃO" titulo="Casos preparados" />
    {sessao.erro ? <><p className="erro-texto" role="alert">{sessao.erro}</p><button className="botao botao-sec" onClick={sessao.recarregar}>Tentar de novo</button></> : <p role="status">A carregar…</p>}
  </Bloco>

  return (
    <div className="pilha-g">
      <Bloco>
        <Cabecalho kicker="SIMULADO" titulo="Casos preparados">Cada caso cria um agricultor e uma apólice marcados [DEMO] na Huíla e corre o motor real até ao fim. Correr outra vez recomeça esse caso.</Cabecalho>
        {aviso && <p role="status" className={aviso.ok ? 'ok-texto' : 'erro-texto'}>{aviso.texto}</p>}
        <ul className="demo-casos">{CASOS.map((c) => {
          const r = resultados[c.codigo]
          const eventos = r?.eventos?.length ? r.eventos : r?.evento ? [r.evento] : []
          return <li key={c.codigo}>
            <h3>{c.titulo}</h3>
            <p>{c.historia}</p>
            <p className={`demo-desfecho ${c.tom}`}>{c.desfecho}</p>
            <button className="botao botao-sec" disabled={!!aCorrer} onClick={() => correrCaso(c)}>{aCorrer === c.codigo ? 'A correr…' : r ? 'Correr outra vez' : 'Correr este caso'}</button>
            {eventos.length > 0 && <div className="demo-resultado">
              {eventos.map((e, i) => <ResultadoEvento key={`${e.id}-${i}`} e={e} />)}
              {eventos.some((e) => e.estado === 'EmRevisao') && <p>Para decidir, entre como Operador e abra Eventos. Se aprovar, o Gestor autoriza em <Link to="/nossa/pagamentos">Pagamentos</Link>.</p>}
              <Link to="/nossa/eventos">Ver em Eventos</Link>
            </div>}
          </li>
        })}</ul>
        <div className="linha">
          <button className="botao botao-sec" disabled={!!aCorrer} onClick={() => correr('carteira', async () => (await demo.carteira()).mensagem ?? 'Carteira criada.')}>Criar carteira de demonstração</button>
          <button className="botao botao-perigo" disabled={!!aCorrer} onClick={() => { if (window.confirm('Apagar todos os dados [DEMO]?')) void correr('apagar', async () => { const n = (await demo.apagar()).agricultoresRemovidos; setResultados({}); return `${n} agricultores [DEMO] removidos.` }) }}>Limpar demonstração</button>
        </div>
      </Bloco>
      <SessaoDemo />
    </div>
  )
}
