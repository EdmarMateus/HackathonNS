import { useEffect, useState } from 'react'
import { ScreenHeader } from '../../components/layout/ScreenHeader'
import { TimelineItem } from '../../components/domain/TimelineItem'
import { RainScale } from '../../components/ui/RainScale'
import { Icon } from '../../components/ui/Icon'
import { apolicesApi } from '../../services/api'
import type { AcompanhamentoResponse, ApoliceResponse, AvaliacaoMultiFonteApoliceResponse, ClimaApoliceResponse } from '../../services/api'
import { formatAoa, formatDate } from '../../lib/format'

type Props = {
  apolice: ApoliceResponse | null
  onBack: () => void
  onNext: () => void
  notify?: (message: string) => void
}

/** Acompanhamento das fases, dados em atraso e avaliação multi-fonte (CHIRPS, Copernicus, ECMWF, ERA5, INAMET, GGPEN). */
export function Monitoring({ apolice, onBack, onNext, notify }: Props) {
  const [acomp, setAcomp] = useState<AcompanhamentoResponse | null>(null)
  const [clima, setClima] = useState<ClimaApoliceResponse | null>(null)
  const [multi, setMulti] = useState<AvaliacaoMultiFonteApoliceResponse | null>(null)
  const [simulating, setSimulating] = useState(false)

  useEffect(() => {
    if (!apolice?.id) return
    const controller = new AbortController()
    Promise.all([
      apolicesApi.acompanhamento(apolice.id, { signal: controller.signal }),
      apolicesApi.clima(apolice.id, 30, { signal: controller.signal }),
      apolicesApi.avaliacaoFontes(apolice.id, { signal: controller.signal }),
    ]).then(([a, c, m]) => {
      if (a) setAcomp(a)
      if (c) setClima(c)
      if (m) setMulti(m)
    }).catch(() => {})
    return () => controller.abort()
  }, [apolice?.id])

  async function simularCenario(tipo: 'seca' | 'excesso' | 'unica') {
    if (!apolice?.id) { onNext(); return }
    setSimulating(true)
    try {
      const faseAlvo = multi?.fases[0]
      const gSeca = faseAlvo?.gatilhoSecaMm ?? 60
      const gExc = faseAlvo?.gatilhoExcessoMm ?? 180
      const leituras = tipo === 'seca'
        ? [
            { fonteCodigo: 'CHIRPS', chuvaMm: Math.max(5, Math.round(gSeca * 0.5)) },
            { fonteCodigo: 'COPERNICUS', chuvaMm: Math.max(5, Math.round(gSeca * 0.55)) },
            { fonteCodigo: 'ECMWF', chuvaMm: Math.round(gSeca * 1.2) },
            { fonteCodigo: 'ERA5', chuvaMm: Math.round(gSeca * 1.1) },
          ]
        : tipo === 'excesso'
          ? [
              { fonteCodigo: 'CHIRPS', chuvaMm: Math.round(gExc * 1.25) },
              { fonteCodigo: 'ECMWF', chuvaMm: Math.round(gExc * 1.3) },
              { fonteCodigo: 'COPERNICUS', chuvaMm: Math.round(gExc * 0.85) },
              { fonteCodigo: 'ERA5', chuvaMm: Math.round(gExc * 1.22) },
            ]
          : [
              { fonteCodigo: 'CHIRPS', chuvaMm: Math.max(5, Math.round(gSeca * 0.5)) },
              { fonteCodigo: 'COPERNICUS', chuvaMm: Math.round(gSeca * 1.4) },
              { fonteCodigo: 'ECMWF', chuvaMm: Math.round(gSeca * 1.35) },
              { fonteCodigo: 'ERA5', chuvaMm: Math.round(gSeca * 1.3) },
            ]
      const res = await apolicesApi.simularAvaliacaoFontes(apolice.id, {
        faseId: faseAlvo?.faseId ?? null,
        leituras,
        persistirEvento: tipo !== 'unica',
      })
      setMulti(res)
      const atualizado = await apolicesApi.acompanhamento(apolice.id)
      if (atualizado) setAcomp(atualizado)
      notify?.(res.algumGatilhoDisparado
        ? `Gatilho disparado (${formatAoa(res.indemnizacaoTotalEstimada)})`
        : 'Gatilho não disparado (< 2 fontes concordantes)')
    } catch {
      notify?.('Não foi possível simular avaliação multi-fonte')
    } finally {
      setSimulating(false)
    }
  }

  const fases = acomp?.fases ?? []
  const fasePrincipal = fases.find((f) => f.estado === 'EmObservacao') ?? fases[0]
  const chuvaAtual = fasePrincipal?.acumuladoMm ?? 64
  const diasBar = (clima?.dias ?? []).slice(-16)
  const bars = diasBar.length > 0
    ? diasBar.map((d) => ({ height: Math.max(8, Math.min(72, Math.round((d.milimetros ?? 0) * 3))), missing: d.milimetros === null, prelim: !!d.preliminar }))
    : [30, 42, 22, 70, 44, 20, 58, 31, 12, 48, 37, 65, 28, 54, 30, 17].map((h, i) => ({ height: h, missing: false, prelim: i === 13 }))

  const fontesResumo = multi?.fases[0]?.resultado.fontes ?? []

  return (
    <div className="screen-content">
      <ScreenHeader title="A minha lavra" subtitle={`Monitorização • Apólice ${apolice?.numero ?? '#NS-2026–0041'}`} onBack={onBack} />
      <span className="preliminary floating-pill">• {multi?.algumGatilhoDisparado ? 'Gatilho activado (≥ 2 fontes)' : 'Acompanhamento activo'}</span>

      <section className="timeline-card white-card">
        <div className="section-title">Fases da campanha</div>
        {fases.length > 0 ? fases.map((f) => (
          <TimelineItem
            key={f.faseId}
            color={f.estado === 'Fechada' ? 'green' : f.estado === 'SuspensaDadosInsuficientes' ? 'gray' : 'orange'}
            title={f.nome}
            detail={`${f.estadoNome} • ${f.acumuladoMm.toFixed(1)} mm (${f.diasComDados}/${f.diasJanela} dias)`}
            date={`${formatDate(f.dataInicio)} → ${formatDate(f.dataFim)}`}
          />
        )) : (
          <>
            <TimelineItem color="green" title="Estabelecimento" detail="Concluída • P30 final 52 mm" date="01/12 → 30/12/2026" />
            <TimelineItem color="orange" title="Floração" detail="Ativa • dia 24 de 30 • ≤ 64 mm" date="28/01 → 26/02/2027" />
          </>
        )}
      </section>

      <section className="chart-card white-card">
        <div className="section-title"><Icon name="cloudRain" size={12} /> Chuva diária • {fasePrincipal?.nome ?? 'Fase activa'} {chuvaAtual.toFixed(1)} mm <span className="orange-dot" /></div>
        <div className="bar-chart">
          {bars.map((b, index) => <i key={index} style={{ height: `${b.height}px` }} className={b.prelim ? 'orange' : ''} />)}
        </div>
        <div className="chart-legend"><span><i className="blue-dot" /> Observado</span><span><i className="orange-dot" /> Preliminar</span><span><i className="missing-dot" /> Em falta</span></div>
        <RainScale value={Math.round(chuvaAtual)} />
      </section>

      <section className="realtime-card white-card">
        <div className="section-title">Fontes de Dados (mínimo 2 para disparar) <span className="orange-dot" /></div>
        <div className="realtime-warning">
          <Icon name="calendar" size={14} />
          <span>
            <strong>{multi?.algumGatilhoDisparado ? `Evento confirmado • ${formatAoa(multi.indemnizacaoTotalEstimada)}` : 'A aguardar confirmação de ≥ 2 fontes'}</strong>
            <small>Fontes configuradas: {(multi?.fontesConfiguradas ?? ['CHIRPS', 'COPERNICUS', 'ECMWF', 'ERA5']).join(', ')}</small>
          </span>
        </div>
        {fontesResumo.length > 0 ? fontesResumo.map((f) => (
          <DataRow
            key={f.fonteCodigo}
            label={f.fonteCodigo}
            value={`${f.chuvaMm.toFixed(1)} mm • ${f.disparouSeca ? 'Disparou Seca' : f.disparouExcesso ? 'Disparou Excesso' : 'Normal'}`}
            tone={f.disparouSeca || f.disparouExcesso ? 'danger' : 'muted'}
          />
        )) : (
          <>
            <DataRow label="CHIRPS v3" value="Disponível para cruzamento" tone="warning" />
            <DataRow label="Copernicus C3S" value="Disponível para cruzamento" tone="muted" />
            <DataRow label="ECMWF / ERA5" value="Disponível para cruzamento" tone="muted" />
          </>
        )}
        <div className="realtime-actions">
          <button onClick={() => simularCenario('seca')} disabled={simulating}>Simular: ≥ 2 fontes (Seca)</button>
          <button onClick={() => simularCenario('excesso')} disabled={simulating}>Simular: ≥ 2 fontes (Excesso)</button>
        </div>
      </section>

      <section className="decision-card">
        <div className="decision-icon"><Icon name="check" size={18} /></div>
        <div>
          <strong>Falta de dado NÃO é 0 mm.</strong>
          <p>O gatilho da apólice só é activado quando pelo menos duas fontes disponíveis apontam ausência ou excesso de chuva.</p>
          <span><Icon name="check" size={11} /> Regra multi-fonte activa (≥ 2 fontes)</span>
        </div>
      </section>

      <div className="flow-footer"><button className="primary-button" onClick={onNext}>Abrir Dossier de Indemnização <span>→</span></button></div>
    </div>
  )
}

function DataRow({ label, value, tone }: { label: string; value: string; tone: string }) {
  return <div className="monitoring-data-row"><span><Icon name="radio" size={11} /> {label}</span><b className={tone}>{value}</b></div>
}
