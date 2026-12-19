import { useEffect, useMemo, useState } from 'react'
import { FlowLayout } from '../../components/layout/FlowLayout'
import { RainScale } from '../../components/ui/RainScale'
import { Icon } from '../../components/ui/Icon'
import { cotacoesApi, produtosApi } from '../../services/api'
import type { CotacaoResponse, ProdutoResponse } from '../../services/api'
import { formatAoa } from '../../lib/format'

type Props = {
  parcelaId: string
  dataSementeira: string
  rain: number
  setRain: (value: number) => void
  onBack: () => void
  onNext: () => void
}

/** Terceiro passo: simulação interactiva dos limiares reais do produto/cotação da API (seca e excesso). */
export function Simulator({ parcelaId, dataSementeira, rain, setRain, onBack, onNext }: Props) {
  const [produtos, setProdutos] = useState<ProdutoResponse[]>([])
  const [cotacao, setCotacao] = useState<CotacaoResponse | null>(null)
  const [faseIdx, setFaseIdx] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    produtosApi.listar({ signal: controller.signal }).then(setProdutos).catch(() => {})
    if (parcelaId && dataSementeira) {
      cotacoesApi.criar({ parcelaId, dataSementeira }, { signal: controller.signal })
        .then(setCotacao)
        .catch(() => {})
    }
    return () => controller.abort()
  }, [parcelaId, dataSementeira])

  const produto = useMemo(() => {
    if (cotacao?.produto) {
      const match = produtos.find((p) => p.id === cotacao.produto?.id)
      if (match) return match
    }
    return produtos.find((p) => p.cultura === cotacao?.cultura && p.activo) ?? produtos.find((p) => p.activo) ?? null
  }, [produtos, cotacao])

  const fases = useMemo(() => {
    if (cotacao?.fases?.length) {
      return cotacao.fases.map((f) => ({
        nome: f.nome,
        pesoCapital: f.pesoCapital,
        capitalFase: f.valorMaximo,
        gatilhoSeca: f.gatilhoMm,
        saidaSeca: f.saidaMm,
        gatilhoExcesso: Math.max(180, Math.round(f.gatilhoMm * 2.5)),
        saidaExcesso: Math.max(300, Math.round(Math.max(180, f.gatilhoMm * 2.5) * 1.6)),
      }))
    }
    if (produto?.fases?.length) {
      const capTotal = cotacao?.capital ?? produto.capitalPorHectare * 2
      return produto.fases.map((f) => ({
        nome: f.nome,
        pesoCapital: f.pesoCapital,
        capitalFase: Math.round(capTotal * f.pesoCapital),
        gatilhoSeca: f.gatilhoMm,
        saidaSeca: f.saidaMm,
        gatilhoExcesso: Math.max(180, Math.round(f.gatilhoMm * 2.5)),
        saidaExcesso: Math.max(300, Math.round(Math.max(180, f.gatilhoMm * 2.5) * 1.6)),
      }))
    }
    return [
      { nome: 'Estabelecimento', pesoCapital: 0.4, capitalFase: 200000, gatilhoSeca: 60, saidaSeca: 20, gatilhoExcesso: 180, saidaExcesso: 300 },
      { nome: 'Floração', pesoCapital: 0.6, capitalFase: 300000, gatilhoSeca: 90, saidaSeca: 30, gatilhoExcesso: 225, saidaExcesso: 360 },
    ]
  }, [cotacao, produto])

  const fase = fases[Math.min(faseIdx, fases.length - 1)] ?? fases[0]

  const sim = useMemo(() => {
    if (rain < fase.gatilhoSeca) {
      const sev = fase.gatilhoSeca > fase.saidaSeca
        ? Math.min(1, Math.max(0, (fase.gatilhoSeca - rain) / (fase.gatilhoSeca - fase.saidaSeca)))
        : 0
      const valor = Math.round(fase.capitalFase * sev)
      return {
        tone: 'orange' as const,
        title: sev >= 0.75 ? 'Seca Severa' : 'Seca Moderada / Ligeira',
        pct: Math.round(sev * 100),
        payout: formatAoa(valor),
        desc: `Chuva (${rain} mm) abaixo do gatilho de seca (${fase.gatilhoSeca} mm). Requer confirmação de ≥ 2 fontes.`,
      }
    }
    if (rain > fase.gatilhoExcesso) {
      const sev = Math.min(1, Math.max(0, (rain - fase.gatilhoExcesso) / (fase.saidaExcesso - fase.gatilhoExcesso)))
      const valor = Math.round(fase.capitalFase * sev)
      return {
        tone: 'blue' as const,
        title: 'Chuva Excessiva',
        pct: Math.round(sev * 100),
        payout: formatAoa(valor),
        desc: `Chuva (${rain} mm) acima do gatilho de excesso (${fase.gatilhoExcesso} mm). Requer confirmação de ≥ 2 fontes.`,
      }
    }
    return {
      tone: 'green' as const,
      title: 'Chuva Normal',
      pct: 0,
      payout: formatAoa(0),
      desc: `Entre ${fase.gatilhoSeca} mm e ${fase.gatilhoExcesso} mm não há sinistro paramétrico.`,
    }
  }, [rain, fase])

  const maxSlider = Math.max(320, Math.round(fase.saidaExcesso * 1.1))

  return (
    <FlowLayout title="E se chover pouco ou demais?" subtitle="Simulador • Passo 3 de 5" step={3} onBack={onBack} onNext={onNext} nextLabel="Ver cotação">
      <div className="segment-control">
        {fases.map((f, i) => (
          <button key={f.nome} className={i === faseIdx ? 'selected' : ''} onClick={() => setFaseIdx(i)}>
            {f.nome.replace(/^Fase \d+ · /, '')}
            <small>{Math.round(f.pesoCapital * 100)}% do capital</small>
          </button>
        ))}
      </div>

      <section className={`scenario-card ${sim.tone}`}>
        <small>Cenário selecionado • {produto?.nome ?? 'Produto activo'}</small>
        <h2>{sim.title}</h2>
        <div className="scenario-values">
          <span>Cobertura<strong>{sim.pct}%</strong></span>
          <span>Receberia<strong>{sim.payout}</strong></span>
        </div>
        <p>{sim.desc}</p>
      </section>

      <section className="rain-card white-card">
        <div className="rain-card-head">
          <span>Chuva na fase<strong>{rain} <small>mm</small></strong></span>
          <span>Capital da fase<strong>{formatAoa(fase.capitalFase)}</strong></span>
        </div>
        <input className="rain-slider" type="range" min="0" max={maxSlider} value={rain} onChange={(event) => setRain(Number(event.target.value))} />
        <div className="slider-labels">
          <span>0</span>
          <span>{fase.gatilhoSeca}</span>
          <span>{fase.gatilhoExcesso}</span>
          <span>{maxSlider} mm</span>
        </div>
        <RainScale value={rain} />
      </section>

      <div className="scenario-choices">
        <button className={sim.tone === 'orange' ? 'active orange' : ''} onClick={() => setRain(Math.round((fase.gatilhoSeca + fase.saidaSeca) / 2))}>
          <Icon name="sun" size={17} /><strong>Sem Chuva /<br />Seca</strong><small>≤ {fase.gatilhoSeca} mm</small>
        </button>
        <button className={sim.tone === 'green' ? 'active green' : ''} onClick={() => setRain(Math.round((fase.gatilhoSeca + fase.gatilhoExcesso) / 2))}>
          <Icon name="cloudRain" size={17} /><strong>Chuva Normal</strong><small>A lavra cresce bem</small>
        </button>
        <button className={sim.tone === 'blue' ? 'active blue' : ''} onClick={() => setRain(Math.round((fase.gatilhoExcesso + fase.saidaExcesso) / 2))}>
          <Icon name="cloudRain" size={17} /><strong>Chuva Excessiva</strong><small>≥ {fase.gatilhoExcesso} mm</small>
        </button>
      </div>

      <section className="payment-table white-card">
        <div className="section-title">Tabela de pagamento por faixa</div>
        <div className="table-head"><span>Seca</span><span>Excesso</span></div>
        <div className="table-row"><span>≤ {fase.saidaSeca} mm <b>100%</b></span><span>≥ {fase.gatilhoExcesso} mm <b>Início</b></span></div>
        <div className="table-row"><span>≤ {Math.round(fase.saidaSeca + (fase.gatilhoSeca - fase.saidaSeca) * 0.5)} mm <b>50%</b></span><span>≥ {Math.round(fase.gatilhoExcesso + (fase.saidaExcesso - fase.gatilhoExcesso) * 0.5)} mm <b>50%</b></span></div>
        <div className={`table-row ${sim.tone === 'orange' ? 'selected' : ''}`}><span>&lt; {fase.gatilhoSeca} mm <b>Linear</b></span><span>≥ {fase.saidaExcesso} mm <b>100%</b></span></div>
        <div className="simulator-note"><Icon name="help" size={13} /> O gatilho real só dispara quando pelo menos 2 fontes disponíveis (CHIRPS, Copernicus, ECMWF, ERA5, INAMET, GGPEN) confirmam o evento.</div>
      </section>
    </FlowLayout>
  )
}
