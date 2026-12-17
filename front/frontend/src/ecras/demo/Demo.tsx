/** D01 demonstração (só com VITE_DEMO=1, só Gestor; o backend exige PodeConfigurar e não existe X-Demo-* fora de Development/Testing). */
import { useState } from 'react'
import { demo } from '../../api/servicos'
import { dadosMudaram } from '../../estado/dados'
import { Bloco, Cabecalho, mensagemDeErro } from '../kit'
import { DEMO_ACTIVA } from './flag'

const CENARIOS: [string, string][] = [['A', 'A · seca na floração, com indemnização'], ['B', 'B · chuva normal, sem indemnização'], ['B2', 'B2 · pedido recusado'], ['C', 'C · dados insuficientes, suspensa']]
const FLUXOS: [string, string][] = [['Seca', 'Seca → pago (simulado)'], ['ExcessoChuva', 'Excesso de chuva → pago (simulado)'], ['Divergencia', 'Fontes divergentes → revisão do Operador'], ['SemActivacao', 'Sem activação'], ['EventoDuplicado', 'Evento duplicado'], ['FalhaDeDados', 'Falha de dados']]

export function Demo() {
  const [registo, setRegisto] = useState<{ ok: boolean; texto: string }[]>([])
  const [ocupado, setOcupado] = useState(false)
  if (!DEMO_ACTIVA) return null
  async function correr(f: () => Promise<string>) {
    setOcupado(true)
    try { const t = await f(); setRegisto((r) => [{ ok: true, texto: t }, ...r].slice(0, 8)); dadosMudaram() } catch (x) { setRegisto((r) => [{ ok: false, texto: mensagemDeErro(x) }, ...r].slice(0, 8)) } finally { setOcupado(false) }
  }
  return (
    <div className="pilha-g">
      <Bloco>
        <Cabecalho kicker="DEMONSTRAÇÃO" titulo="Cenários de demonstração">Cria dados marcados [DEMO]. Não aparece na build de produção (VITE_DEMO desligado).</Cabecalho>
        <div className="grade-botoes">{CENARIOS.map(([c, r]) => <button key={c} className="botao botao-sec" disabled={ocupado} onClick={() => correr(async () => { const x = await demo.cenario(c); return `Cenário ${x.cenario}: ${x.descricao}` })}>{r}</button>)}</div>
        <div className="grade-botoes">{['A', 'B', 'C'].map((c) => <button key={c} className="botao-texto" disabled={ocupado} onClick={() => correr(async () => (await demo.avancar(c)).mensagem ?? 'Avançado.')}>Avançar 10 dias · {c}</button>)}</div>
      </Bloco>
      <Bloco>
        <Cabecalho titulo="Fluxos completos" />
        <div className="grade-botoes">{FLUXOS.map(([c, r]) => <button key={c} className="botao botao-sec" disabled={ocupado} onClick={() => correr(async () => (await demo.fluxo(c)).mensagem ?? `Fluxo ${c} concluído.`)}>{r}</button>)}</div>
        <div className="linha">
          <button className="botao botao-sec" disabled={ocupado} onClick={() => correr(async () => (await demo.carteira()).mensagem ?? 'Carteira criada.')}>Carteira de demonstração</button>
          <button className="botao botao-perigo" disabled={ocupado} onClick={() => { if (window.confirm('Apagar todos os dados [DEMO]?')) void correr(async () => `${(await demo.apagar()).agricultoresRemovidos} agricultores [DEMO] removidos.`) }}>Limpar demo</button>
        </div>
      </Bloco>
      <Bloco><Cabecalho titulo="Resultado" /><ul className="consola-registo" aria-live="polite">{registo.map((r, i) => <li key={i} className={r.ok ? 'ok' : 'falhou'}>{r.texto}</li>)}</ul></Bloco>
    </div>
  )
}
