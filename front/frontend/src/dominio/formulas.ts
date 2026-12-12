import type { Formula } from '../api/tipos'

/** Fórmulas e definições mostradas no ecrã (o "i" de cada indicador e os passos). */
export const FORMULAS: Formula[] = [
  { codigo: 'premio', nome: 'Prémio a pagar', formula: 'Puro = Capital × Taxa; Margem = Puro × Margem%; Imposto = (Puro + Margem) × Imposto%; Total = Puro + Margem + Imposto', descricao: 'Quanto o agricultor paga para ficar protegido.', exemplo: '500 000 × 4,2% = 21 000; 21 000 × 28% = 5 880; 26 880 × 3% = 806,40; total 27 686,40 AOA' },
  { codigo: 'severidade', nome: 'Severidade da seca', formula: 'Severidade = (Gatilho − Chuva) ÷ (Gatilho − Saída), entre 0 e 1', descricao: 'Que parte da fase está perdida pela falta de chuva.', exemplo: '(90 − 44) ÷ (90 − 30) = 46 ÷ 60 = 0,77' },
  { codigo: 'indemnizacao', nome: 'Indemnização da fase', formula: 'Valor = Capital × Peso da fase × Severidade', descricao: 'Quanto a fase paga. O total das fases nunca passa do capital.', exemplo: '500 000 × 60% × 0,77 = 230 000 AOA' },
  { codigo: 'qualidade', nome: 'Qualidade dos dados', formula: 'Dias com leitura ÷ dias da janela ≥ 80% para decidir', descricao: 'Sem 80% dos dias, a decisão fica suspensa. Dados em falta nunca contam como zero antes de decidir.', exemplo: '24 de 30 dias = 80% → decide; 18 de 30 = 60% → suspensa' },
  { codigo: 'sinistralidade', nome: 'Sinistralidade', formula: 'Indemnizações calculadas ÷ prémios recebidos', descricao: 'Quanto se paga por cada kwanza recebido em prémios.', exemplo: '230 000 ÷ 55 372,80 = 415%' },
  { codigo: 'taxaIndemnizacao', nome: 'Taxa de indemnização', formula: 'Apólices com indemnização ÷ apólices com decisão', descricao: 'Que parte das apólices decididas recebeu dinheiro.', exemplo: '1 de 2 apólices decididas = 50%' },
]

export const formula = (codigo: string) => FORMULAS.find((f) => f.codigo === codigo)
