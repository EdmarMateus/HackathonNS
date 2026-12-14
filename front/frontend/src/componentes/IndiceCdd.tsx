import type { AvaliacaoFase } from '../api/tipos'
import { aoa, percentagem } from '../dominio/formato'

/** Fase medida em dias secos seguidos (CDD): o pluviómetro em mm não se aplica. */
export function IndiceCdd({ fase, capital }: { fase: AvaliacaoFase; capital: number }) {
  const dias = fase.valorIndice
  const g = fase.gatilhoMm
  const s = fase.saidaMm
  const fechada = fase.estado === 'Fechada'
  const fraccao = dias == null ? 0 : Math.min(1, dias / s)
  return (
    <div className="pilha" role="group" aria-label={`${fase.nome}: dias secos seguidos`}>
      <p><strong>Índice: dias secos seguidos</strong> <span className="secundario">(dias com menos de 1 mm)</span></p>
      <div className="culturas-barra" role="img" aria-label={dias == null ? 'Ainda sem leituras' : `${dias} de ${s} dias`}>
        <span style={{ width: `${fraccao * 100}%`, background: dias != null && dias > g ? '#c0533b' : 'var(--chuva, #2f7f9b)' }} />
      </div>
      <dl className="resumo">
        <div><dt>Maior sequência seca</dt><dd className="valor">{dias == null || fase.diasComDados === 0 ? 'ainda sem leituras (não é zero)' : `${dias} dia${dias === 1 ? '' : 's'}`}</dd></div>
        <div><dt>Começa a pagar</dt><dd>com mais de {g} dias seguidos</dd></div>
        <div><dt>Paga o máximo</dt><dd>com {s} dias seguidos ou mais ({aoa(capital * fase.pesoCapital)}, {percentagem(fase.pesoCapital)} do valor seguro)</dd></div>
        <div><dt>Quanto vai receber</dt><dd>{fechada && fase.valorCalculado != null ? aoa(fase.valorCalculado) : fase.estado === 'SuspensaDadosInsuficientes' ? 'não decidido (dados insuficientes, não é zero)' : 'só há valor quando a fase fechar'}</dd></div>
      </dl>
    </div>
  )
}
