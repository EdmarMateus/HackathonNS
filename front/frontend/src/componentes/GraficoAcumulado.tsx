import { useId, useState } from 'react'
import { data, mm, numero, somarDias, diasEntre, hoje } from '../dominio/formato'
import type { AvaliacaoFase } from '../api/tipos'

/**
 * Chuva acumulada dia a dia numa fase, contra o gatilho e a saída.
 * Dias sem leitura ficam marcados como "sem dado" (o acumulado não é inventado).
 * Tem sempre a tabela equivalente.
 */
export function GraficoAcumulado({ fase }: { fase: AvaliacaoFase }) {
  const id = useId()
  const [tabela, setTabela] = useState(false)
  const total = fase.diasJanela
  const porDia = new Map(fase.leituras.map((l) => [l.data.slice(0, 10), l]))
  const ultimoDiaPassado = Math.min(total, Math.max(0, diasEntre(fase.dataInicio, hoje()) + 1))
  const dias: { i: number; d: string; mm: number | null; acumulado: number; fonte: string | null; futuro: boolean }[] = []
  for (let i = 0, soma = 0; i < total; i++) {
    const d = somarDias(fase.dataInicio, i)
    const l = porDia.get(d)
    if (l) soma += l.milimetros
    dias.push({ i, d, mm: l?.milimetros ?? null, acumulado: soma, fonte: l?.fonte ?? null, futuro: i >= ultimoDiaPassado && !l })
  }
  const acumulado = dias.at(-1)?.acumulado ?? 0
  const max = Math.max(fase.gatilhoMm * 1.25, acumulado * 1.1, 10)
  const L = 640
  const A = 240
  const m = { e: 44, d: 12, t: 12, b: 28 }
  const x = (i: number) => m.e + (i / Math.max(total - 1, 1)) * (L - m.e - m.d)
  const y = (v: number) => A - m.b - (v / max) * (A - m.t - m.b)
  const conhecidos = dias.filter((d) => !d.futuro)
  const caminho = conhecidos.map((d, k) => `${k ? 'L' : 'M'}${x(d.i).toFixed(1)},${y(d.acumulado).toFixed(1)}`).join(' ')
  const semDado = dias.filter((d) => d.mm === null && !d.futuro)
  const resumo = `Chuva acumulada na ${fase.nome}: ${mm(fase.acumuladoMm)} em ${fase.diasComDados} de ${fase.diasJanela} dias. Gatilho ${mm(fase.gatilhoMm)}, saída ${mm(fase.saidaMm)}. ${semDado.length} dias passados sem dado.`

  return (
    <figure className="grafico">
      <div className="linha entre">
        <figcaption><strong>{fase.nome}</strong> <span className="secundario">· {data(fase.dataInicio)} a {data(fase.dataFim)}</span></figcaption>
        <button className="botao-texto" aria-expanded={tabela} aria-controls={`${id}-t`} onClick={() => setTabela((v) => !v)}>{tabela ? 'Ver gráfico' : 'Ver como tabela'}</button>
      </div>
      {!tabela && (
        <svg viewBox={`0 0 ${L} ${A}`} role="img" aria-label={resumo} className="grafico-svg">
          <rect x={m.e} y={y(fase.saidaMm)} width={L - m.e - m.d} height={A - m.b - y(fase.saidaMm)} className="zona-max" />
          <rect x={m.e} y={y(fase.gatilhoMm)} width={L - m.e - m.d} height={y(fase.saidaMm) - y(fase.gatilhoMm)} className="zona-parte" />
          {[0, fase.saidaMm, fase.gatilhoMm].map((v) => <text key={v} x={m.e - 6} y={y(v) + 4} textAnchor="end" className="eixo">{numero(v)}</text>)}
          <line x1={m.e} x2={L - m.d} y1={y(fase.gatilhoMm)} y2={y(fase.gatilhoMm)} className="pluvio-gatilho" />
          <text x={L - m.d} y={y(fase.gatilhoMm) - 6} textAnchor="end" className="rotulo-linha">Começa a pagar abaixo de {numero(fase.gatilhoMm)} mm</text>
          <line x1={m.e} x2={L - m.d} y1={y(fase.saidaMm)} y2={y(fase.saidaMm)} className="pluvio-saida" />
          <text x={L - m.d} y={y(fase.saidaMm) - 6} textAnchor="end" className="rotulo-linha">Paga o máximo com {numero(fase.saidaMm)} mm</text>
          {semDado.map((d) => <g key={d.i} className="sem-dado"><line x1={x(d.i)} x2={x(d.i)} y1={m.t} y2={A - m.b} /><text x={x(d.i)} y={A - m.b + 22} textAnchor="middle">?</text></g>)}
          {dias.filter((d) => d.mm && d.mm > 0).map((d) => <rect key={`b${d.i}`} x={x(d.i) - 3} y={y(d.mm!) } width="6" height={A - m.b - y(d.mm!)} className="barra-dia" />)}
          {caminho && <path d={caminho} className="linha-acumulado" />}
          {conhecidos.length > 0 && <circle cx={x(conhecidos[conhecidos.length - 1].i)} cy={y(conhecidos[conhecidos.length - 1].acumulado)} r="5" className="ponto-actual" />}
          <text x={m.e} y={A - 6} className="eixo">dia 1</text>
          <text x={L - m.d} y={A - 6} textAnchor="end" className="eixo">dia {total}</text>
        </svg>
      )}
      <p className="legenda pequeno"><span className="chave chave-linha" /> chuva acumulada <span className="chave chave-barra" /> chuva do dia <span className="chave chave-sem" /> dia sem dado (?)</p>
      {tabela && (
        <div className="tabela-rolar" id={`${id}-t`} tabIndex={0} role="region" aria-label={`Tabela da chuva na ${fase.nome}`}>
          <table className="tabela">
            <caption className="sr-only">{resumo}</caption>
            <thead><tr><th scope="col">Dia</th><th scope="col">Data</th><th scope="col" className="num">Chuva do dia</th><th scope="col" className="num">Acumulado</th><th scope="col">Fonte</th></tr></thead>
            <tbody>
              {dias.map((d) => (
                <tr key={d.i}>
                  <td className="num">{d.i + 1}</td><td>{data(d.d)}</td>
                  <td className="num">{d.mm !== null ? mm(d.mm) : d.futuro ? 'ainda não chegou' : 'sem dado'}</td>
                  <td className="num">{d.futuro ? '—' : mm(d.acumulado)}</td>
                  <td>{d.fonte === 'Simulada' ? 'Simulada (demo)' : d.fonte === 'Inamet' ? 'INAMET' : d.fonte ?? '—'}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </figure>
  )
}
