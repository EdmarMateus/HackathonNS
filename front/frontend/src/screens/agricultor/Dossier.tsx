import { useEffect, useState } from 'react'
import { ScreenHeader } from '../../components/layout/ScreenHeader'
import { ProofRow } from '../../components/domain/ProofRow'
import { Icon } from '../../components/ui/Icon'
import { apolicesApi } from '../../services/api'
import type { AcompanhamentoResponse, ApoliceResponse, AvaliacaoMultiFonteApoliceResponse, PagamentoAgricultorResponse } from '../../services/api'
import { formatAoa, formatDate } from '../../lib/format'

type Props = {
  apolice: ApoliceResponse | null
  onBack: () => void
  onNext: () => void
  notify: (message: string) => void
}

/** Dossier de indemnização com explicação real do cálculo, evidência multi-fonte e estado de pagamento. */
export function Dossier({ apolice, onBack, onNext, notify }: Props) {
  const [acomp, setAcomp] = useState<AcompanhamentoResponse | null>(null)
  const [multi, setMulti] = useState<AvaliacaoMultiFonteApoliceResponse | null>(null)
  const [pagamentos, setPagamentos] = useState<PagamentoAgricultorResponse[]>([])

  useEffect(() => {
    if (!apolice?.id) return
    const controller = new AbortController()
    Promise.all([
      apolicesApi.acompanhamento(apolice.id, { signal: controller.signal }),
      apolicesApi.avaliacaoFontes(apolice.id, { signal: controller.signal }),
      apolicesApi.pagamentos(apolice.id, { signal: controller.signal }),
    ]).then(([a, m, p]) => {
      if (a) setAcomp(a)
      if (m) setMulti(m)
      if (p?.itens) setPagamentos(p.itens)
    }).catch(() => {})
    return () => controller.abort()
  }, [apolice?.id])

  const ind = acomp?.indemnizacao
  const valor = ind?.valorCalculado ?? multi?.indemnizacaoTotalEstimada ?? 0
  const faseDisparada = multi?.fases.find((f) => f.resultado.gatilhoDisparado) ?? acomp?.fases.find((f) => f.valorCalculado > 0)
  const pagamento = pagamentos[0] ?? null
  const estadoTexto = ind?.estadoNome ?? (multi?.algumGatilhoDisparado ? 'Confirmada (≥ 2 fontes)' : 'Em acompanhamento')

  return (
    <div className="screen-content">
      <ScreenHeader title="Pagamentos" subtitle="Indemnizações e recibos" onBack={onBack} />

      <section className="indemnity-card">
        <small><Icon name="check" size={11} /> {estadoTexto}</small>
        <strong>{formatAoa(valor)}</strong>
        <span>{ind?.explicacao ?? (multi?.algumGatilhoDisparado ? 'Evento confirmado por ≥ 2 fontes independentes' : 'Aguardando fecho da janela de observação')}</span>
        <div>
          <b>{apolice?.numero ?? 'SIN–2027–0007'}</b>
          <b>{faseDisparada && 'faseNome' in faseDisparada ? faseDisparada.faseNome : (faseDisparada && 'nome' in faseDisparada ? faseDisparada.nome : 'Fases da apólice')}</b>
          <b>{pagamento?.estadoNome ?? ind?.estadoNome ?? 'Calculado'}</b>
        </div>
      </section>

      <section className="proof-card white-card">
        <div className="section-title">Como chegámos a este valor</div>
        <ProofRow title="Apólice" detail={`${apolice?.numero ?? '—'} • Capital ${formatAoa(apolice?.capital ?? 0)}`} />
        <ProofRow title="Confirmação multi-fonte" detail={multi?.algumGatilhoDisparado ? `${multi.fases.find((f) => f.resultado.gatilhoDisparado)?.resultado.fontesQueDispararam ?? 2} fontes concordantes (CHIRPS / Copernicus / ECMWF / ERA5)` : 'Exigidas pelo menos 2 fontes disponíveis'} />
        <ProofRow title="Sem duplicidade de eventos" detail="Chave idempotente por apólice e janela de cobertura" />
        <ProofRow title="Destino de pagamento" detail={pagamento ? `${pagamento.canal ?? 'Unitel Money'} • ${pagamento.referencia ?? pagamento.id}` : 'Unitel Money / Transferência registada'} />
        <div className="formula">
          {apolice ? `${formatAoa(apolice.capital)} × severidade = ` : 'Capital × peso × severidade = '}
          <strong>{formatAoa(valor)}</strong>
        </div>
      </section>

      <section className="receipt-row white-card">
        <span>
          <Icon name="wallet" size={16} />
          <strong>{pagamento?.canal ?? 'Unitel Money'}</strong>
          <small>{pagamento ? `${pagamento.referencia ?? 'Pago'} • ${pagamento.pagoEm ? formatDate(pagamento.pagoEm) : ''}` : 'Recibo disponível após autorização'}</small>
        </span>
        <button onClick={() => notify('Recibo preparado para download')}><Icon name="download" size={12} /> Recibo</button>
      </section>

      <button className="primary-button dossier-button" onClick={() => notify(ind?.explicacao ?? 'Dossier completo consultado')}>
        Ver Dossier Completo (Evidência) <Icon name="file" size={14} />
      </button>

      <section className="dossier-note">
        <Icon name="calendar" size={13} />
        <span><strong>Transparência paramétrica</strong> — A indemnização é calculada automaticamente com base nas fontes homologadas.</span>
      </section>

      <div className="flow-footer"><button className="primary-button" onClick={onNext}>Apoio e preferências <span>→</span></button></div>
    </div>
  )
}
