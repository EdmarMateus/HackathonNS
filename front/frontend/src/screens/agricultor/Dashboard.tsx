import { useEffect, useState } from 'react'
import { ScreenHeader } from '../../components/layout/ScreenHeader'
import { RainScale } from '../../components/ui/RainScale'
import { Icon } from '../../components/ui/Icon'
import agroLandscape from '../../assets/agro-landscape.jpg'
import { apolicesApi } from '../../services/api'
import type { AcompanhamentoResponse, ApoliceResponse } from '../../services/api'
import { formatAoa, formatDate } from '../../lib/format'

type Props = {
  farmerName: string
  province: string
  apolice: ApoliceResponse | null
  onNavigate: (screen: number) => void
}

/** Tela inicial: estado da campanha, atalhos e fases da lavra com dados reais da API. */
export function Dashboard({ farmerName, province, apolice, onNavigate }: Props) {
  const [acomp, setAcomp] = useState<AcompanhamentoResponse | null>(null)

  useEffect(() => {
    if (!apolice?.id) { setAcomp(null); return }
    const controller = new AbortController()
    apolicesApi.acompanhamento(apolice.id, { signal: controller.signal })
      .then((a) => { if (a) setAcomp(a) })
      .catch(() => {})
    return () => controller.abort()
  }, [apolice?.id])

  const fases = acomp?.fases ?? []
  const faseAtiva = fases.find((f) => f.estado === 'EmObservacao') ?? fases[0]
  const chuvaMm = faseAtiva ? Math.round(faseAtiva.acumuladoMm) : 64
  const gatilhoMm = faseAtiva?.gatilhoMm ?? 80
  const primeiroNome = farmerName.trim().split(/\s+/)[0] || 'Agricultor'

  return (
    <div className="screen-content dashboard-content">
      <section className="dashboard-hero">
        <div className="hero-landscape" style={{ backgroundImage: `linear-gradient(180deg, #06251e20 0%, #082a2088 100%), url(${agroLandscape})` }}>
          <span className="hero-pill">
            <Icon name="calendar" size={11} /> {apolice ? `Apólice ${apolice.estadoNome.toLowerCase()} • ${apolice.numero}` : 'Sem apólice activa'}
          </span>
        </div>
        <ScreenHeader eyebrow="AgroProteção Paramétrica" title={`Olá, ${primeiroNome}`} subtitle={`${province} • Campanha 2026/27`} />
      </section>

      <section className="weather-card elevated-card">
        <div className="card-topline">
          <span><Icon name="cloudRain" size={12} /> Chuva acumulada • {faseAtiva?.nome ?? 'Floração'}</span>
          <span className="preliminary">• {faseAtiva ? faseAtiva.estadoNome : 'Acompanhamento'}</span>
        </div>
        <div className="metric-line">
          <strong>{chuvaMm}</strong><span>mm</span>
          <span className="metric-window">
            {faseAtiva ? `Dia ${faseAtiva.diasComDados} de ${faseAtiva.diasJanela}` : 'Janela de fase'}<br />da janela
          </span>
        </div>
        <RainScale value={chuvaMm} />
        <div className="warning-box">
          <strong>{chuvaMm < gatilhoMm ? `Abaixo do gatilho de seca (< ${gatilhoMm} mm)` : `Acima do gatilho de seca (${gatilhoMm} mm)`}</strong><br />
          <span>{faseAtiva?.explicacao ?? 'O disparo automático requer confirmação de pelo menos 2 fontes (CHIRPS, Copernicus, ECMWF, ERA5).'}</span>
        </div>
        <div className="meta-grid">
          <span>Sementeira<strong>{apolice ? formatDate(apolice.dataSementeira) : '—'}</strong></span>
          <span>Capital<strong>{apolice ? formatAoa(apolice.capital) : '—'}</strong></span>
        </div>
        <div className="source-line"><Icon name="file" size={11} /> Fontes: {acomp?.estacao?.nome ?? 'INAMET + CHIRPS + Copernicus + ECMWF + ERA5'}</div>
      </section>

      <section className="campaign-card white-card">
        <div className="campaign-icon"><Icon name="calendar" size={16} /></div>
        <div className="dot-progress">
          {Array.from({ length: 24 }, (_, index) => (
            <i key={index} className={index < Math.min(24, faseAtiva?.diasComDados ?? 20) ? 'filled' : ''} />
          ))}
        </div>
        <p className="pending-day">• {faseAtiva ? `${faseAtiva.diasComDados} de ${faseAtiva.diasJanela} dias com leitura` : 'Registe ou seleccione uma apólice'}</p>
      </section>

      <div className="quick-actions">
        <button onClick={() => onNavigate(4)}><span><Icon name="plus" size={17} /></span><strong>Simular Nova<br />Cobertura</strong></button>
        <button onClick={() => onNavigate(7)}><span><Icon name="cloudRain" size={17} /></span><strong>Ver Detalhes<br />da Chuva</strong></button>
        <button onClick={() => onNavigate(9)}><span><Icon name="help" size={17} /></span><strong>Ajuda / Apoio</strong></button>
      </div>

      <section className="phases-card white-card">
        <div className="section-title">As suas fases <span>{apolice ? formatAoa(apolice.capital) : 'Sem cobertura'}</span></div>
        {fases.length > 0 ? fases.map((f) => (
          <PhaseRow
            key={f.faseId}
            tone={f.estado === 'Fechada' ? 'green' : f.estado === 'SuspensaDadosInsuficientes' ? 'gray' : 'orange'}
            icon={f.estado === 'Fechada' ? 'check' : 'calendar'}
            title={f.nome}
            detail={`${f.estadoNome} • ${f.valorCalculado > 0 ? formatAoa(f.valorCalculado) : `${f.acumuladoMm.toFixed(1)} mm`}`}
          />
        )) : (
          <>
            <PhaseRow tone="orange" icon="calendar" title="Simular cobertura" detail="Escolha uma parcela e simule a chuva" />
            <PhaseRow tone="gray" icon="file" title="Cotação e pagamento" detail="Contrate e pague o prémio" />
          </>
        )}
      </section>
    </div>
  )
}

function PhaseRow({ tone, icon, title, detail }: { tone: string; icon: 'check' | 'calendar' | 'file'; title: string; detail: string }) {
  return <div className="phase-row"><span className={`phase-icon ${tone}`}><Icon name={icon} size={14} /></span><span><strong>{title}</strong><small>{detail}</small></span><Icon name="arrowRight" size={13} /></div>
}
