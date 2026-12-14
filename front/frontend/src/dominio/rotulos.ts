/**
 * Mapa ÚNICO de rótulos PT para valores de enum que vêm do back (ou do mock).
 * Nenhum ecrã mostra um enum cru: usa `rotulo(valor)`, que devolve o texto PT
 * ou, para um valor novo ainda sem rótulo, o separa em palavras ("NovoValor" → "Novo valor").
 */
import type { CenarioDemo, VarianteRecusa } from '../api/tipos'

export const ROTULOS: Record<string, string> = {
  // Perfis / actores
  Sistema: 'Sistema',
  Agricultor: 'Agricultor',
  FuncionarioNossa: 'Funcionário NOSSA',
  Funcionario: 'Funcionário NOSSA',
  Inspector: 'Inspector',
  // Acções de auditoria
  CriarApolice: 'Criou a apólice',
  RecusarApolice: 'Recusou o pedido',
  PagarPremioSimulado: 'Pagou o prémio (simulação)',
  PublicarVersaoProduto: 'Publicou nova versão do produto',
  CriarCaso: 'Abriu um caso',
  MensagemCaso: 'Escreveu no caso',
  DecisaoCaso: 'Decidiu o caso',
  CalcularIndemnizacao: 'Calculou a indemnização',
  AutorizarIndemnizacao: 'Autorizou a indemnização',
  SuspenderIndemnizacao: 'Suspendeu o pagamento',
  RetomarIndemnizacao: 'Retomou o pagamento',
  ConfirmarPagamentoSimulado: 'Confirmou o pagamento simulado',
  ReprocessarAvaliacao: 'Reprocessou a avaliação',
  CenarioDemo: 'Carregou um cenário de demonstração',
  RemoverDemo: 'Apagou os dados de demonstração',
  CriarMissao: 'Criou uma missão',
  AceitarMissao: 'Aceitou uma missão',
  EnviarRelatorio: 'Enviou o relatório técnico',
  RevisaoRelatorio: 'Reviu o relatório técnico',
  // Entidades
  Apolice: 'Apólice',
  Produto: 'Produto',
  Caso: 'Caso',
  Indemnizacao: 'Indemnização',
  Demo: 'Demonstração',
  Missao: 'Missão',
  // Tipos de caso
  DadosInsuficientes: 'Dados insuficientes',
  IndemnizacaoAcimaDoLimite: 'Indemnização acima do limite',
  Reclamacao: 'Reclamação',
  ReclamacaoAgricultor: 'Reclamação do agricultor',
  Outro: 'Outro',
  // Decisões de caso
  AutorizarPagamento: 'Autorizar pagamento',
  SuspenderPagamento: 'Suspender pagamento',
  RetomarPagamento: 'Retomar pagamento',
  PedirInformacao: 'Pedir informação ao agricultor',
  Encerrar: 'Encerrar caso',
  // Estados (fallback; os badges têm o seu próprio texto)
  AguardaAutorizacao: 'Calculado, por autorizar',
  Calculada: 'Calculado, por autorizar',
  Autorizada: 'Autorizado, por pagar',
  PagaSimulada: 'Pago (simulação)',
  SemDireito: 'Sem direito',
  Suspensa: 'Suspenso',
  AguardaInformacao: 'A aguardar informação',
  Concluido: 'Concluído',
  EmAnalise: 'Em análise',
  Normal: 'Normal',
  // Eventos e fontes
  ChuvaDiaria: 'Chuva diária',
  AlertaSeca: 'Alerta de seca',
  Inamet: 'INAMET',
  Ggpen: 'GGPEN',
  Simulada: 'Simulada (demonstração)',
  // Variantes do B2
  CulturaSemProduto: 'cultura sem seguro',
  ForaDoPrazo: 'fora do prazo',
}

/** Valor de enum → texto PT. Nunca devolve o valor cru em CamelCase. */
export function rotulo(valor: string | null | undefined): string {
  if (!valor) return '—'
  if (ROTULOS[valor]) return ROTULOS[valor]
  // "B2-ForaDoPrazo" e semelhantes
  const m = /^([ABC]2?)-(\w+)$/.exec(valor)
  if (m) return rotuloCenario(m[1] as CenarioDemo, m[2] as VarianteRecusa)
  if (/^[A-Z][a-z]+([A-Z][a-z]*)+$/.test(valor)) {
    const palavras = valor.replace(/([a-z])([A-Z])/g, '$1 $2').toLowerCase()
    return palavras.charAt(0).toUpperCase() + palavras.slice(1)
  }
  return valor
}

/** "B2 · fora do prazo". */
export function rotuloCenario(c: CenarioDemo | string, variante?: VarianteRecusa | string | null) {
  return variante ? `${c} · ${ROTULOS[variante] ?? rotulo(variante)}` : String(c)
}

/** Substitui enums crus dentro de um texto livre (detalhes de auditoria, mensagens do servidor). */
export function limparTexto(texto: string | null | undefined): string {
  if (!texto) return ''
  return texto
    .replace(/\b([ABC]2?)-(CulturaSemProduto|ForaDoPrazo)\b/g, (_, c: string, v: string) => rotuloCenario(c, v))
    .replace(/\(([A-Z][a-z]+(?:[A-Z][a-z]*)*)\)/g, (todo: string, v: string) => (ROTULOS[v] || /[a-z][A-Z]/.test(v) ? `(${rotulo(v).toLowerCase()})` : todo))
    .replace(/\b(FuncionarioNossa|ConfirmarPagamentoSimulado|CenarioDemo|PagarPremioSimulado|AguardaAutorizacao|PagaSimulada|IndemnizacaoAcimaDoLimite|DadosInsuficientes|CulturaSemProduto|ForaDoPrazo)\b/g, (v: string) => rotulo(v))
}
