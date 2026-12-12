import type { Agricultor, Apolice, Caso, Explicacao, Fazenda, IndemnizacaoDetalhe, PainelResumo, Parcela } from '../api/tipos'

export type Carteira = {
  agricultores: Agricultor[]
  fazendas: Fazenda[]
  parcelas: Parcela[]
  apolices: Apolice[]
  painel: PainelResumo
  indemnizacoes: IndemnizacaoDetalhe[]
  casos: Caso[]
  /** Explicações das apólices activas/encerradas (para qualidade de dados). */
  explicacoes: Explicacao[]
  /** O servidor tem a lista de indemnizações com autorização (contrato proposto)? */
  comAutorizacao: boolean
}

export type Indicador = { chave: string; nome: string; valor: number | null; formato: 'numero' | 'aoa' | 'percentagem'; definicao: string; formula: string; frase: string; lista?: string }

const soma = (l: number[]) => l.reduce((s, x) => s + x, 0)

/** Indicadores do painel, com definição, fórmula e a frase para o júri (docs/APRESENTACAO.md). */
export function calcularIndicadores(c: Carteira): Indicador[] {
  const emVigor = c.apolices.filter((a) => a.estado === 'Activa' || a.estado === 'Encerrada')
  const emitidas = c.apolices.filter((a) => a.estado !== 'Recusada' && a.estado !== 'Cotada')
  const premiosEmitidos = soma(emitidas.map((a) => a.premioTotal))
  const premiosRecebidos = soma(emVigor.map((a) => a.premioTotal))
  const ind = c.indemnizacoes.filter((i) => i.valorCalculado > 0)
  const calculadas = c.comAutorizacao ? soma(ind.map((i) => i.valorCalculado)) : c.painel.totalCalculado
  const autorizadas = c.comAutorizacao ? soma(ind.filter((i) => i.estado === 'Autorizada' || i.estado === 'PagaSimulada').map((i) => i.valorCalculado)) : null
  const pagas = c.comAutorizacao ? soma(ind.filter((i) => i.estado === 'PagaSimulada').map((i) => i.valorCalculado)) : c.painel.totalPagoSimulado
  const decididas = c.explicacoes.filter((e) => e.decisao.estado === 'ComIndemnizacao' || e.decisao.estado === 'SemIndemnizacao')
  const comIndemnizacao = decididas.filter((e) => e.decisao.estado === 'ComIndemnizacao')
  const agricultoresComFazenda = new Set(c.fazendas.map((f) => f.agricultorId)).size
  return [
    { chave: 'agricultores', nome: 'Agricultores únicos', valor: c.agricultores.length, formato: 'numero', definicao: 'Pessoas registadas, contadas uma vez cada.', formula: 'contagem de agricultores distintos (NIF)', frase: `Temos ${c.agricultores.length} agricultores; ${agricultoresComFazenda} já registaram terra.`, lista: '/nossa/agricultores' },
    { chave: 'fazendas', nome: 'Fazendas', valor: c.fazendas.length, formato: 'numero', definicao: 'Terrenos registados. Um agricultor pode ter várias.', formula: 'contagem de fazendas', frase: 'Contamos fazendas à parte de agricultores: um agricultor pode ter várias.', lista: '/nossa/agricultores' },
    { chave: 'activas', nome: 'Apólices activas', valor: c.apolices.filter((a) => a.estado === 'Activa').length, formato: 'numero', definicao: 'Apólices com prémio pago e cobertura a decorrer. Ter conta não é ter cobertura.', formula: 'apólices no estado Activa', frase: 'Só contamos como protegido quem pagou o prémio.', lista: '/nossa/apolices?estado=Activa' },
    { chave: 'capital', nome: 'Capital segurado', valor: soma(emVigor.map((a) => a.capital)), formato: 'aoa', definicao: 'Máximo que a NOSSA pode ter de pagar nas apólices em vigor.', formula: 'Σ capital das apólices activas e encerradas', frase: 'É a exposição máxima da carteira.', lista: '/nossa/apolices?estado=Activa' },
    { chave: 'premiosEmitidos', nome: 'Prémios emitidos', valor: premiosEmitidos, formato: 'aoa', definicao: 'Prémios das apólices aceites, pagos ou não.', formula: 'Σ prémio das apólices aceites (a aguardar pagamento, activas, encerradas)', frase: 'Emitido não é recebido: separamos os dois.', lista: '/nossa/apolices' },
    { chave: 'premiosRecebidos', nome: 'Prémios recebidos (simulado)', valor: premiosRecebidos, formato: 'aoa', definicao: 'Prémios com pagamento confirmado (simulação).', formula: 'Σ prémio das apólices activas e encerradas', frase: 'Na demonstração o pagamento é simulado.', lista: '/nossa/apolices?estado=Activa' },
    { chave: 'calculadas', nome: 'Indemnizações calculadas', valor: calculadas, formato: 'aoa', definicao: 'Valores que o motor calculou com a chuva da estação. Calculado não é pago.', formula: 'Σ capital × peso × severidade, por fase fechada', frase: 'A plataforma calcula sozinha, sem vistoria.', lista: '/nossa/indemnizacoes' },
    { chave: 'autorizadas', nome: 'Indemnizações autorizadas', valor: autorizadas, formato: 'aoa', definicao: 'Valores confirmados pela NOSSA (ou pela regra automática abaixo do limite).', formula: 'Σ indemnizações autorizadas ou pagas', frase: 'A decisão de pagar é da NOSSA.', lista: '/nossa/indemnizacoes' },
    { chave: 'pagas', nome: 'Indemnizações pagas (simulado)', valor: pagas, formato: 'aoa', definicao: 'Valores enviados ao agricultor (simulação).', formula: 'Σ indemnizações no estado pago', frase: 'Só aqui o agricultor recebeu.', lista: '/nossa/indemnizacoes' },
    { chave: 'sinistralidade', nome: 'Sinistralidade', valor: premiosRecebidos > 0 ? calculadas / premiosRecebidos : null, formato: 'percentagem', definicao: 'Quanto se paga por cada kwanza recebido em prémios.', formula: 'indemnizações calculadas ÷ prémios recebidos', frase: 'Num ano de seca passa de 100%: é para isso que serve o resseguro.' },
    { chave: 'taxa', nome: 'Taxa de indemnização', valor: decididas.length ? comIndemnizacao.length / decididas.length : null, formato: 'percentagem', definicao: 'Que parte das apólices decididas recebeu indemnização.', formula: 'apólices com indemnização ÷ apólices com decisão', frase: 'Mostra se os gatilhos estão bem calibrados.' },
    { chave: 'casos', nome: 'Casos abertos', valor: c.casos.filter((k) => k.estado !== 'Fechado' && k.estado !== 'Decidido').length, formato: 'numero', definicao: 'Pedidos e decisões à espera de alguém da NOSSA.', formula: 'casos não fechados nem decididos', frase: 'Tudo o que precisa de uma pessoa aparece aqui.', lista: '/nossa/casos' },
  ]
}

export type QualidadeEstacao = { estacaoId: string; nome: string; ultimaLeitura: string | null; diasComDados: number; diasJanela: number; janelasBloqueadas: number }

/** Qualidade dos dados por estação, a partir das fases das apólices em vigor. */
export function qualidadePorEstacao(explicacoes: Explicacao[]): QualidadeEstacao[] {
  const m = new Map<string, QualidadeEstacao & { vistas: Set<string> }>()
  for (const e of explicacoes) {
    if (!e.estacao) continue
    const q = m.get(e.estacao.id) ?? { estacaoId: e.estacao.id, nome: e.estacao.nome, ultimaLeitura: null, diasComDados: 0, diasJanela: 0, janelasBloqueadas: 0, vistas: new Set<string>() }
    for (const f of e.fases) {
      const chave = `${f.dataInicio}|${f.dataFim}`
      if (q.vistas.has(chave)) continue
      q.vistas.add(chave)
      q.diasComDados += f.diasComDados
      q.diasJanela += f.estado === 'EmObservacao' ? Math.max(f.diasComDados, 0) : f.diasJanela
      if (f.estado === 'SuspensaDadosInsuficientes') q.janelasBloqueadas += 1
      for (const l of f.leituras) if (!q.ultimaLeitura || l.data > q.ultimaLeitura) q.ultimaLeitura = l.data
    }
    m.set(e.estacao.id, q)
  }
  return [...m.values()].map(({ vistas: _v, ...q }) => q)
}

/** Apólices por província (via parcela → fazenda). */
export function porProvincia(c: Pick<Carteira, 'apolices' | 'parcelas' | 'fazendas'>) {
  const r = new Map<string, { provincia: string; apolices: number; activas: number; capital: number; recusadas: number }>()
  for (const a of c.apolices) {
    const p = c.parcelas.find((x) => x.id === a.parcelaId)
    const f = c.fazendas.find((x) => x.id === p?.fazendaId)
    const nome = f?.localizacao.provinciaNome ?? 'Sem província'
    const x = r.get(nome) ?? { provincia: nome, apolices: 0, activas: 0, capital: 0, recusadas: 0 }
    x.apolices += 1
    if (a.estado === 'Activa') x.activas += 1
    if (a.estado === 'Recusada') x.recusadas += 1
    if (a.estado === 'Activa' || a.estado === 'Encerrada') x.capital += a.capital
    r.set(nome, x)
  }
  return [...r.values()].sort((a, b) => b.apolices - a.apolices)
}
