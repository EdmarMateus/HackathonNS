import { useServidor } from '../estado/servidor'
import { useToasts } from '../estado/dados'
import { useSimulado } from '../estado/simulado'
import { Icone } from './Icone'

/** Faixa permanente: servidor a acordar (Render free). */
export function Faixas() {
  const s = useServidor()
  return (
    <div aria-live="polite">
      {(s.lentos > 0 || s.aRepetir > 0) && <div className="faixa faixa-acordar"><span className="roda" aria-hidden="true" /> A acordar o servidor, pode demorar até 1 minuto. Os seus dados não se perdem.</div>}
    </div>
  )
}

/** No topo do ecrã sempre que algum dado mostrado é da demonstração (fonte DEMO). */
export function FaixaDemo() {
  return useSimulado() ? <div className="faixa faixa-mock" role="note"><Icone nome="aviso" tamanho={18} /> SIMULADO · este ecrã tem dados de demonstração (fonte DEMO): não são chuva nem apólices reais</div> : null
}

export function FaixaPagamentoSimulado() {
  return <div className="faixa faixa-pagamento" role="note"><Icone nome="moeda" tamanho={18} /> PAGAMENTO SIMULADO · nenhum dinheiro real é movimentado</div>
}

export function Toasts() {
  const lista = useToasts()
  return (
    <div className="toasts" aria-live="polite" aria-atomic="false">
      {lista.map((t) => <div key={t.id} className={`toast tom-${t.tom ?? 'chuva'}`}><strong>{t.titulo}</strong>{t.texto && <p>{t.texto}</p>}</div>)}
    </div>
  )
}
