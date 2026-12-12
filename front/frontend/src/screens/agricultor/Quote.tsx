import { useState } from 'react'
import { FlowLayout } from '../../components/layout/FlowLayout'
import { AvisoRiscoBase, CotacaoRecusada, FaseCotacao, PremioDetalhe } from '../../components/domain/CotacaoDetalhe'
import { Icon } from '../../components/ui/Icon'
import { useCotacao, useParcelas } from '../../features/cotacao/useCotacao'
import { ApiError, apolicesApi } from '../../services/api'
import type { ApoliceResponse } from '../../services/api'
import { formatAoa, formatDate } from '../../lib/format'

type Props = {
  parcelaId: string
  dataSementeira: string
  onChangeParcela: (id: string) => void
  onChangeData: (date: string) => void
  onBack: () => void
  onHome: () => void
  /** Chamado com a apólice criada (estado AguardaPagamento) para seguir para o pagamento. */
  onAccepted: (apolice: ApoliceResponse) => void
}

/** Quarto passo: cotação real da API, explicada, com o risco de base visível antes da aceitação. */
export function Quote({ parcelaId, dataSementeira, onChangeParcela, onChangeData, onBack, onHome, onAccepted }: Props) {
  const parcelas = useParcelas()
  const effectiveParcelaId = parcelaId || parcelas.data[0]?.id || ''
  const cotacao = useCotacao(effectiveParcelaId, dataSementeira)
  const [riscoAceite, setRiscoAceite] = useState(false)
  const [submitting, setSubmitting] = useState(false)
  const [submitError, setSubmitError] = useState('')

  const parcela = parcelas.data.find((item) => item.id === effectiveParcelaId)
  const quote = cotacao.data
  const elegivel = quote?.elegivel === true && quote.premio !== null

  async function aceitar() {
    if (!quote || !elegivel) return
    setSubmitting(true)
    setSubmitError('')
    try {
      const apolice = await apolicesApi.criar({ parcelaId: effectiveParcelaId, dataSementeira })
      if (apolice.estado === 'Recusada') setSubmitError(apolice.motivoRecusa ?? 'O pedido foi recusado.')
      else onAccepted(apolice)
    } catch (error) {
      setSubmitError(error instanceof ApiError ? error.message : 'Não foi possível criar a apólice.')
    } finally {
      setSubmitting(false)
    }
  }

  const nextLabel = submitting ? 'A criar apólice…' : elegivel ? `Aceitar e pagar ${formatAoa(quote.premio!.total)}` : 'Aceitar e pagar'

  return <FlowLayout
    title="Cotação & Consentimentos"
    subtitle="Resumo da cotação"
    step={4}
    onBack={onBack}
    onNext={quote && !quote.elegivel ? undefined : aceitar}
    nextLabel={nextLabel}
    nextDisabled={!elegivel || !riscoAceite || submitting || cotacao.loading}
  >
    <section className="quote-params white-card">
      <label className="field">
        <span>Parcela</span>
        <div className="input-wrap">
          <select value={effectiveParcelaId} onChange={(event) => onChangeParcela(event.target.value)} disabled={parcelas.loading || parcelas.data.length === 0}>
            {parcelas.loading && <option value="">A carregar parcelas…</option>}
            {!parcelas.loading && parcelas.data.length === 0 && <option value="">Sem parcelas registadas</option>}
            {parcelas.data.map((item) => <option key={item.id} value={item.id}>{item.nome} • {item.culturaNome} • {item.areaHectares.toLocaleString('pt-BR')} ha</option>)}
          </select>
        </div>
      </label>
      <label className="field">
        <span>Data de sementeira</span>
        <div className="input-wrap"><input type="date" value={dataSementeira} onChange={(event) => onChangeData(event.target.value)} /></div>
      </label>
      {parcelas.error && <p className="error-text">{parcelas.error}</p>}
      {!parcelas.loading && !parcelas.error && parcelas.data.length === 0 && <p className="error-text">Ainda não há parcelas. Registe a parcela no passo anterior para pedir uma cotação.</p>}
    </section>

    {cotacao.loading && <section className="white-card quote-state" aria-busy="true"><Icon name="refresh" size={14} /> A calcular a cotação…</section>}

    {!cotacao.loading && cotacao.error && <section className="white-card quote-state">
      <p className="error-text">{cotacao.error}</p>
      <button className="ghost-button" onClick={cotacao.retry}><Icon name="refresh" size={14} /> Tentar de novo</button>
    </section>}

    {!cotacao.loading && quote && !quote.elegivel && <>
      <CotacaoRecusada motivos={quote.motivosRecusa} onAjustar={onBack} onInicio={onHome} />
      <AvisoRiscoBase texto={quote.avisoRiscoBase} />
    </>}

    {!cotacao.loading && quote && elegivel && <>
      <section className="quote-card white-card">
        <div className="quote-context">
          <Icon name="file" size={12} /> {quote.produto?.nome ?? parcela?.culturaNome}{parcela && ` • ${parcela.areaHectares.toLocaleString('pt-BR')} ha`}
          <span>Capital {formatAoa(quote.capital)}</span>
        </div>
        {quote.capitalExplicacao && <p className="capital-explicacao">{quote.capitalExplicacao}</p>}
        <PremioDetalhe premio={quote.premio!} taxa={quote.produto?.taxaPremio} />
        <div className="validity">
          <Icon name="calendar" size={11} /> Sementeira {formatDate(quote.dataSementeira)}
          {quote.prazoAdesaoAte && <> • Adesão possível até <strong>{formatDate(quote.prazoAdesaoAte)}</strong></>}
          {' '}• Alterações de área, cultura, local ou data exigem nova cotação.
        </div>
      </section>

      <AvisoRiscoBase texto={quote.avisoRiscoBase} estacao={quote.estacao ? `${quote.estacao.nome} • ${quote.estacao.provinciaNome}` : undefined} distanciaKm={quote.distanciaEstacaoKm} />

      {quote.fases.length > 0 && <section className="fases-cotacao white-card">
        <div className="section-title">O que está coberto <span>{quote.fases.length} fases</span></div>
        {quote.fases.map((fase, index) => <FaseCotacao key={fase.nome} fase={fase} index={index} />)}
      </section>}

      <label className="consent-row">
        <input type="checkbox" checked={riscoAceite} onChange={(event) => setRiscoAceite(event.target.checked)} />
        <span>Li o aviso de risco de base e percebo que o pagamento depende da chuva medida na estação, não na minha lavra.</span>
      </label>
      {submitError && <p className="error-text" role="alert">{submitError}</p>}
    </>}
  </FlowLayout>
}
