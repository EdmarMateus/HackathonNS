import type { AvaliacaoFase } from '../api/tipos'
import { diasEntre, hoje } from './formato'

/** Dias até a fase fechar (contando hoje, em Luanda). null se a janela já terminou. */
export function diasEmFalta(f: Pick<AvaliacaoFase, 'dataFim' | 'diasJanela'>) {
  const n = diasEntre(hoje(), f.dataFim) + 1
  return n > 0 ? Math.min(n, f.diasJanela) : null
}
