import { useId } from 'react'
import { mm, numero } from '../dominio/formato'
import { valorFase } from '../dominio/calculadores'
import type { EstadoAvaliacaoFase } from '../api/tipos'
import { ValorMonetario, type Qualificador } from './Texto'

type Props = {
  /** Chuva acumulada (mm). `null` = ainda não há leituras: nunca desenhar zero artificial. */
  milimetros: number | null
  gatilhoMm: number
  saidaMm: number
  /** Para o valor ao lado. Sem capital/peso, só mostra a chuva. */
  capital?: number
  pesoCapital?: number
  estado?: EstadoAvaliacaoFase
  /** Valor devolvido pela API (prevalece sobre a conta local). */
  valorApi?: number | null
  titulo?: string
  /** Enche ao aparecer (usar só no primeiro ecrã). */
  encher?: boolean
  mini?: boolean
}

const TOPO = 24
const BASE = 296
const ALTURA = BASE - TOPO

/**
 * O PLUVIÓMETRO: tubo de vidro com escala em mm, nível de água, marca do gatilho
 * (a partir daqui começa a pagar) e da saída (daqui para baixo paga o máximo),
 * zonas legendadas em texto e o valor em AOA ao lado.
 */
export function Pluviometro({ milimetros, gatilhoMm, saidaMm, capital, pesoCapital, estado, valorApi, titulo, encher, mini }: Props) {
  const id = useId()
  const semDados = milimetros === null
  const p = milimetros ?? 0
  const passo = gatilhoMm > 120 ? 40 : gatilhoMm > 60 ? 20 : 10
  const max = Math.max(Math.ceil((Math.max(gatilhoMm * 1.35, p * 1.08)) / passo) * passo, passo * 3)
  const y = (v: number) => BASE - (Math.min(v, max) / max) * ALTURA
  const nivel = Math.min(p, max) / max
  const suspensa = estado === 'SuspensaDadosInsuficientes'
  const fechada = estado === 'Fechada'
  const estimado = capital !== undefined && pesoCapital !== undefined ? valorFase(capital, { pesoCapital, gatilhoMm, saidaMm }, p) : null
  const valor = valorApi ?? (fechada ? estimado : null) ?? estimado
  const qualificador: Qualificador = fechada && valorApi != null ? 'calculado' : 'estimativa'
  const zona = semDados ? 'sem dados' : p >= gatilhoMm ? 'chuva suficiente: esta fase não paga' : p <= saidaMm ? 'seca grave: paga o máximo da fase' : 'pouca chuva: paga uma parte'
  const descricao = semDados
    ? `Pluviómetro sem leituras. Começa a pagar abaixo de ${mm(gatilhoMm)}; paga o máximo com ${mm(saidaMm)} ou menos.`
    : `Pluviómetro: choveu ${mm(p)}. Começa a pagar abaixo de ${mm(gatilhoMm)}; paga o máximo com ${mm(saidaMm)} ou menos. Zona: ${zona}.`

  if (mini) {
    return (
      <svg className="pluvio-mini" viewBox="0 0 28 64" width="28" height="64" role="img" aria-label={descricao}>
        <rect x="8" y="2" width="12" height="60" rx="6" className="pluvio-vidro" />
        {!semDados && <rect x="9" y={62 - 58 * nivel} width="10" height={58 * nivel} rx="4" className={`pluvio-agua${suspensa ? ' suspensa' : ''}`} />}
        <line x1="4" x2="24" y1={62 - (gatilhoMm / max) * 58} y2={62 - (gatilhoMm / max) * 58} className="pluvio-gatilho" />
        <line x1="6" x2="22" y1={62 - (saidaMm / max) * 58} y2={62 - (saidaMm / max) * 58} className="pluvio-saida" />
      </svg>
    )
  }

  const marcas = Array.from({ length: max / passo + 1 }, (_, i) => i * passo)
  return (
    <figure className="pluviometro">
      <svg viewBox="0 0 330 320" role="img" aria-labelledby={`${id}-d`} className="pluvio-svg">
        <title id={`${id}-d`}>{descricao}</title>
        <defs>
          <clipPath id={`${id}-tubo`}><rect x="70" y={TOPO} width="56" height={ALTURA} rx="20" /></clipPath>
          <pattern id={`${id}-riscas`} width="8" height="8" patternUnits="userSpaceOnUse" patternTransform="rotate(45)"><rect width="8" height="8" fill="var(--chuva)" opacity=".35" /><line x1="0" y1="0" x2="0" y2="8" stroke="var(--chuva)" strokeWidth="4" /></pattern>
        </defs>
        {/* zonas */}
        <g clipPath={`url(#${id}-tubo)`}>
          <rect x="70" y={y(max)} width="56" height={y(gatilhoMm) - y(max)} className="zona-ok" />
          <rect x="70" y={y(gatilhoMm)} width="56" height={y(saidaMm) - y(gatilhoMm)} className="zona-parte" />
          <rect x="70" y={y(saidaMm)} width="56" height={BASE - y(saidaMm)} className="zona-max" />
          {!semDados && (
            <g className={`pluvio-nivel${encher ? ' encher' : ''}`} style={{ transform: `scaleY(${nivel})` }}>
              <rect x="70" y={TOPO} width="56" height={ALTURA} fill={suspensa ? `url(#${id}-riscas)` : 'var(--chuva)'} opacity={suspensa ? 1 : 0.88} />
            </g>
          )}
        </g>
        <rect x="70" y={TOPO} width="56" height={ALTURA} rx="20" className="pluvio-vidro" />
        <rect x="80" y={TOPO + 14} width="6" height={ALTURA - 40} rx="3" className="pluvio-brilho" />
        {/* escala */}
        {marcas.map((v) => (
          <g key={v} className="pluvio-escala">
            <line x1="56" x2="68" y1={y(v)} y2={y(v)} />
            <text x="52" y={y(v) + 4} textAnchor="end">{v}</text>
          </g>
        ))}
        <text x="52" y={TOPO - 8} textAnchor="end" className="pluvio-unidade">mm</text>
        {/* gatilho e saída */}
        <line x1="62" x2="138" y1={y(gatilhoMm)} y2={y(gatilhoMm)} className="pluvio-gatilho" />
        <text x="144" y={y(gatilhoMm) - 4} className="pluvio-rotulo">Começa a pagar</text>
        <text x="144" y={y(gatilhoMm) + 14} className="pluvio-rotulo-num">abaixo de {numero(gatilhoMm)} mm</text>
        <line x1="62" x2="138" y1={y(saidaMm)} y2={y(saidaMm)} className="pluvio-saida" />
        <text x="144" y={y(saidaMm) - 4} className="pluvio-rotulo">Paga o máximo</text>
        <text x="144" y={y(saidaMm) + 14} className="pluvio-rotulo-num">com {numero(saidaMm)} mm ou menos</text>
        {/* zonas em texto */}
        <text x="144" y={Math.max(y(max) + 16, TOPO + 14)} className="pluvio-zona">Chuva suficiente</text>
        {y(saidaMm) - y(gatilhoMm) > 34 && <text x="144" y={(y(gatilhoMm) + y(saidaMm)) / 2 + 12} className="pluvio-zona">Pouca chuva</text>}
        {BASE - y(saidaMm) > 40 && <text x="144" y={BASE - 6} className="pluvio-zona">Seca grave</text>}
        {/* nível actual */}
        {semDados
          ? <text x="98" y={BASE - 14} textAnchor="middle" className="pluvio-sem-dados">sem dados</text>
          : <g className="pluvio-marcador" style={{ transform: `translateY(${y(p) - BASE}px)` }}>
              <line x1="24" x2="70" y1={BASE} y2={BASE} />
              <text x="20" y={BASE + 5} textAnchor="end" className="pluvio-valor-actual">{numero(p)}</text>
            </g>}
      </svg>
      <figcaption>
        {titulo && <strong className="pluvio-titulo">{titulo}</strong>}
        <dl className="pluvio-dados">
          <div><dt>Quanto choveu</dt><dd>{semDados ? <span>Ainda sem leituras <span className="secundario">(não é zero)</span></span> : <><span className="valor">{mm(p)}</span> <span className="secundario">= {numero(p)} litros por m²</span></>}</dd></div>
          <div><dt>Quando começa a pagar</dt><dd>abaixo de <span className="valor">{mm(gatilhoMm)}</span></dd></div>
          {valor !== null && capital !== undefined && (
            <div><dt>{suspensa ? 'Quanto vai receber' : fechada ? 'Valor desta fase' : 'Se a fase fechasse hoje'}</dt>
              <dd>{suspensa ? <span>Por decidir: faltam dados <span className="secundario">(não é zero)</span></span> : <ValorMonetario valor={valor} qualificador={qualificador} />}</dd></div>
          )}
        </dl>
      </figcaption>
    </figure>
  )
}
