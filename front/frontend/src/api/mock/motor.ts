/**
 * Motor paramétrico do mock: replica IndemnizacaoCalculator, ExplicacaoService e
 * os textos do back, usando os calculadores puros de src/dominio.
 */
import { COBERTURA_MINIMA, estadoFase, maximoFase, severidade, totalIndemnizacao, valorFase } from '../../dominio/calculadores'
import { aoa, data, diasEntre, mm, numero, percentagem, somarDias, valor } from '../../dominio/formato'
import type { AvaliacaoFase, EstadoAvaliacaoFase, Leitura, ParametrosFase } from '../tipos'

const NOME_ESTADO: Record<EstadoAvaliacaoFase, string> = {
  EmObservacao: 'Em observação',
  Fechada: 'Fechada',
  SuspensaDadosInsuficientes: 'Suspensa por dados insuficientes',
}

const litros = (n: number) => numero(n)
const fraccao = (n: number) => n.toFixed(2).replace('.', ',')

export function avaliarFase(fase: ParametrosFase & { id: string }, capital: number, sementeira: string, leituras: Leitura[], hoje: string, estacao: string): AvaliacaoFase {
  const inicio = somarDias(sementeira, fase.diaInicio)
  const fim = somarDias(sementeira, fase.diaFim)
  const diasJanela = fase.diaFim - fase.diaInicio + 1
  const naJanela = leituras.filter((l) => l.data >= inicio && l.data <= fim).sort((a, b) => a.data.localeCompare(b.data))
  const p = naJanela.reduce((s, l) => s + l.milimetros, 0)
  const diasComDados = new Set(naJanela.map((l) => l.data)).size
  const estado = estadoFase(diasComDados, diasJanela, naJanela.some((l) => l.data === fim), diasEntre(fim, hoje))
  const { gatilhoMm: g, saidaMm: s } = fase
  const sev = severidade(p, g, s)
  const maximo = maximoFase(capital, fase)
  const v = valorFase(capital, fase, p)
  const fechada = estado === 'Fechada'
  const suspensa = estado === 'SuspensaDadosInsuficientes'

  const passos = [
    `Janela: ${data(inicio)} a ${data(fim)} (${diasJanela} dias). Dias com dados: ${diasComDados} de ${diasJanela}` + (fechada && diasComDados < diasJanela ? ' (≥ 80%: os dias sem leitura contam 0 mm).' : '.'),
    `Chuva acumulada na estação ${estacao}: ${mm(p)} = ${litros(p)} litros por metro quadrado.`,
    `Gatilho ${mm(g)} (abaixo disto começa a pagar); saída ${mm(s)} (igual ou abaixo disto paga o máximo).`,
    p >= g ? `${litros(p)} ≥ ${litros(g)} → severidade 0%` : p <= s ? `${litros(p)} ≤ ${litros(s)} → severidade 100%`
      : `Severidade = (${litros(g)} − ${litros(p)}) ÷ (${litros(g)} − ${litros(s)}) = ${litros(g - p)} ÷ ${litros(g - s)} = ${percentagem(sev)}`,
    suspensa ? `Menos de ${percentagem(COBERTURA_MINIMA)} dos dias com dados → decisão suspensa, sem valor.`
      : `Valor = capital ${valor(capital)} × peso ${percentagem(fase.pesoCapital)} × severidade ${percentagem(sev)} = ${valor(v)} AOA` + (fechada ? '' : ' (provisório: a fase ainda não fechou)'),
  ]

  const chuva = `${mm(p)} (${litros(p)} litros por metro quadrado)`
  const explicacao = fechada
    ? p >= g ? `Choveu ${chuva}, ${p > g ? 'acima do' : 'igual ao'} gatilho de ${mm(g)}, sem perda indemnizável.`
      : p <= s ? `Choveu só ${chuva}, igual ou abaixo de ${mm(s)}: seca grave. Recebe o máximo da fase: ${valor(maximo)} AOA.`
        : `Choveu ${chuva}, abaixo do gatilho de ${mm(g)}. Recebe ${valor(v)} AOA.`
    : suspensa ? `Decisão suspensa: só há dados de ${diasComDados} de ${diasJanela} dias da estação ${estacao} (mínimo 80%). Nesses dias choveu ${chuva}.`
      : `Em observação: até agora choveu ${chuva} em ${diasComDados} de ${diasJanela} dias. Para não haver perda, a fase precisa de ${mm(g)}.`

  const choveu = `${mm(p)} em ${diasComDados} dias — ${litros(p)} litros por metro quadrado`
  const mensagemSimples = fechada
    ? p >= g ? `Choveu ${choveu}. Para esta fase precisávamos de pelo menos ${mm(g)}: choveu o suficiente, por isso esta fase não paga.`
      : `Choveu ${choveu}. Para esta fase precisávamos de pelo menos ${mm(g)}: ${p <= s ? 'choveu muito pouco, foi seca grave' : p < g / 2 ? 'choveu menos de metade' : 'choveu menos do que o necessário'}. Por isso recebe ${valor(v)} AOA desta fase.`
    : suspensa ? `Só recebemos a chuva de ${diasComDados} dos ${diasJanela} dias desta fase (${mm(p)}, ${litros(p)} litros por metro quadrado). Sem dados suficientes não podemos decidir: a decisão fica suspensa (não é zero).`
      : `Até agora choveu ${mm(p)} em ${diasComDados} de ${diasJanela} dias — ${litros(p)} litros por metro quadrado. Esta fase precisa de pelo menos ${mm(g)}.`

  const conta = p >= g ? `choveu ${mm(p)}; gatilho ${litros(g)} → choveu o suficiente, severidade 0 → 0 AOA`
    : p <= s ? `choveu ${mm(p)}; saída ${litros(s)} → severidade 1 → ${valor(capital)} × ${percentagem(fase.pesoCapital)} × 1 = ${valor(v)} AOA`
      : `choveu ${mm(p)}; gatilho ${litros(g)}, saída ${litros(s)} → severidade (${litros(g)}−${litros(p)})/(${litros(g)}−${litros(s)})=${fraccao(sev)} → ${valor(capital)} × ${percentagem(fase.pesoCapital)} × ${fraccao(sev)} = ${valor(v)} AOA`
  const passoResumo = suspensa ? `${fase.nome}: só ${diasComDados} de ${diasJanela} dias com dados (< 80%) → decisão suspensa, sem valor` : `${fase.nome}: ${conta}${fechada ? '' : ' (provisório)'}`

  return {
    faseId: fase.id, nome: fase.nome, dataInicio: inicio, dataFim: fim, pesoCapital: fase.pesoCapital, valorMaximo: maximo,
    gatilhoMm: g, saidaMm: s, acumuladoMm: p, diasComDados, diasJanela, estado, estadoNome: NOME_ESTADO[estado],
    severidade: suspensa ? null : Math.round(sev * 10000) / 10000, valorCalculado: fechada ? v : null,
    explicacao, mensagemSimples, passoResumo, passos, leituras: naJanela,
  }
}

export function consolidar(fases: AvaliacaoFase[], capital: number) {
  const decidida = fases.length > 0 && fases.every((f) => f.estado === 'Fechada')
  const suspensa = fases.some((f) => f.estado === 'SuspensaDadosInsuficientes')
  const soma = fases.reduce((s, f) => s + (f.valorCalculado ?? 0), 0)
  const total = totalIndemnizacao(capital, fases.map((f) => f.valorCalculado ?? 0))
  const passos = fases.map((f) => f.passoResumo)
  passos.push(decidida
    ? `Total: ${fases.map((f) => valor(f.valorCalculado ?? 0)).join(' + ')} = ${valor(soma)} AOA` + (soma > capital ? `, limitado ao capital de ${valor(capital)} AOA → ${valor(total)} AOA` : '')
    : `Ainda sem decisão: ${fases.filter((f) => f.estado === 'Fechada').length} de ${fases.length} fases fechadas.`)
  return { decidida, suspensa, total, passos }
}

export function textoIndemnizacao(total: number, fases: AvaliacaoFase[]) {
  return total > 0
    ? `Indemnização de ${aoa(total)}: ${fases.filter((f) => (f.valorCalculado ?? 0) > 0).map((f) => f.explicacao).join(' ')}`
    : 'Choveu o suficiente em todas as fases: sem indemnização.'
}
