import type { FaseCotacaoResponse, PremioResponse } from '../../services/api'
import { formatAoa, formatDate, formatMm, formatPercent } from '../../lib/format'
import { Icon } from '../ui/Icon'
import { QuoteLine } from './QuoteLine'

/** Prémio em linhas + o cálculo passo a passo devolvido pelo backend. */
export function PremioDetalhe({ premio, taxa }: { premio: PremioResponse; taxa?: number }) {
  return <>
    <QuoteLine label="Prémio Puro" detail={taxa === undefined ? 'Custo do risco' : `Custo do risco (${formatPercent(taxa)} do capital)`} value={formatAoa(premio.puro)} />
    <QuoteLine label="Margem / Custos" detail="Gestão, dados e distribuição" value={formatAoa(premio.margem)} />
    <QuoteLine label="Impostos / Encargos" detail="Imposto sobre prémio + margem" value={formatAoa(premio.imposto)} />
    <div className="total-line"><span><Icon name="check" size={13} /> Total a Pagar</span><strong>{formatAoa(premio.total)}</strong></div>
    {premio.passos.length > 0 && <details className="premio-passos" open>
      <summary><Icon name="file" size={11} /> Como chegámos a este valor</summary>
      <ol>{premio.passos.map((passo) => <li key={passo}>{passo}</li>)}</ol>
    </details>}
  </>
}

/** Uma fase da cobertura explicada em linguagem simples. */
export function FaseCotacao({ fase, index }: { fase: FaseCotacaoResponse; index: number }) {
  return <article className="fase-cotacao">
    <header>
      <span className="fase-index">{index + 1}</span>
      <span><strong>{fase.nome}</strong><small><Icon name="calendar" size={10} /> {formatDate(fase.dataInicio)} → {formatDate(fase.dataFim)}</small></span>
      <b>até {formatAoa(fase.valorMaximo)}</b>
    </header>
    <p className="fase-mensagem">{fase.mensagemSimples}</p>
    <p className="fase-equivalencia"><Icon name="cloudRain" size={12} /> {fase.equivalenciaChuva}</p>
    <dl className="fase-numeros">
      <span><dt>Começa a pagar</dt><dd>≤ {formatMm(fase.gatilhoMm)}</dd></span>
      <span><dt>Paga tudo</dt><dd>≤ {formatMm(fase.saidaMm)}</dd></span>
      <span><dt>Peso</dt><dd>{formatPercent(fase.pesoCapital)}</dd></span>
    </dl>
  </article>
}

/** Aviso de risco de base. Ponto de transparência pedido pela organização: nunca esconder. */
export function AvisoRiscoBase({ texto, estacao, distanciaKm }: { texto: string; estacao?: string; distanciaKm?: number | null }) {
  return <section className="risk-card risk-card-strong" role="note" aria-label="Atenção ao risco de base">
    <strong><Icon name="alert" size={14} /> Atenção ao Risco de Base</strong>
    {estacao && <div className="risk-illustration"><span><Icon name="cloudRain" size={28} /></span><b>{distanciaKm == null ? estacao : `${estacao} • ${distanciaKm.toLocaleString('pt-BR', { maximumFractionDigits: 1 })} km`}</b><span><Icon name="mapPin" size={28} /></span></div>}
    <p>{texto}</p>
  </section>
}

/** Cotação recusada: motivos simples e uma saída clara. */
export function CotacaoRecusada({ motivos, onAjustar, onInicio }: { motivos: string[]; onAjustar: () => void; onInicio: () => void }) {
  return <section className="recusa-card white-card" role="alert">
    <div className="section-title"><span><Icon name="xCircle" size={13} /> Ainda não podemos segurar esta parcela</span></div>
    <ul>{(motivos.length ? motivos : ['O pedido não cumpre as regras do produto.']).map((motivo) => <li key={motivo}>{motivo}</li>)}</ul>
    <button className="primary-button" onClick={onAjustar}><Icon name="arrowLeft" size={14} /> Corrigir os dados da parcela</button>
    <button className="ghost-button" onClick={onInicio}><Icon name="home" size={14} /> Voltar ao início</button>
  </section>
}
