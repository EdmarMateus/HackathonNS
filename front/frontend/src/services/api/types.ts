/**
 * Contrato da API CadeLabs (`/api/v1`), espelhado dos DTOs do backend.
 *
 * Convenções do JSON:
 * - `DateOnly` chega como texto `YYYY-MM-DD`; `DateTime` como ISO 8601.
 * - `decimal` chega como número. Taxas e pesos são fracções (0.042 = 4,2%).
 * - Enums chegam como texto (o backend usa JsonStringEnumConverter).
 */

export type Guid = string
/** Data sem hora, no formato `YYYY-MM-DD`. */
export type DateOnly = string
/** Data e hora em ISO 8601. */
export type DateTimeIso = string

// ---------- Enums ----------

export type Cultura = 'Amendoim' | 'Arroz' | 'BatataDoce' | 'Feijao' | 'Mandioca' | 'Massambala' | 'Massango' | 'Milho' | 'Soja'

export type Provincia =
  | 'Bengo' | 'Benguela' | 'Bie' | 'Cabinda' | 'Cuando' | 'CuanzaNorte' | 'CuanzaSul' | 'Cubango' | 'Cunene'
  | 'Huambo' | 'Huila' | 'IcoloEBengo' | 'Luanda' | 'LundaNorte' | 'LundaSul' | 'Malanje' | 'Moxico'
  | 'MoxicoLeste' | 'Namibe' | 'Uige' | 'Zaire'

export type FonteDados = 'Inamet' | 'Ggpen' | 'Simulada'
export type EstadoApolice = 'Cotada' | 'AguardaPagamento' | 'Activa' | 'Recusada' | 'Encerrada'
export type EstadoAvaliacaoFase = 'EmObservacao' | 'Fechada' | 'SuspensaDadosInsuficientes'
export type EstadoIndemnizacao = 'Calculada' | 'PagaSimulada' | 'SemDireito'
export type TipoEvento = 'ChuvaDiaria' | 'AlertaSeca'
export type TipoNotificacao = 'ApoliceActiva' | 'ApoliceRecusada' | 'AlertaChuva' | 'Indemnizacao' | 'SemIndemnizacao'
export type CenarioDemo = 'A' | 'B' | 'B2'
export type VarianteRecusa = 'CulturaSemProduto' | 'ForaDoPrazo'

// ---------- Referência ----------

export type EstacaoResponse = {
  id: Guid
  nome: string
  provincia: Provincia
  provinciaNome: string
  latitude: number
  longitude: number
  fonte: FonteDados
}

export type FaseCoberturaResponse = {
  id: Guid
  nome: string
  diaInicio: number
  diaFim: number
  pesoCapital: number
  gatilhoMm: number
  saidaMm: number
}

export type ProdutoResponse = {
  id: Guid
  nome: string
  cultura: Cultura
  culturaNome: string
  taxaPremio: number
  margemPercentual: number
  impostoPercentual: number
  capitalPorHectare: number
  prazoAdesaoDiasAposSementeira: number
  activo: boolean
  fases: FaseCoberturaResponse[]
}

export type ProdutoResumoResponse = {
  id: Guid
  nome: string
  taxaPremio: number
  capitalPorHectare: number
}

export type ParcelaResponse = {
  id: Guid
  fazendaId: Guid
  nome: string
  cultura: Cultura
  culturaNome: string
  areaHectares: number
}

// ---------- Cotação ----------

export type CreateCotacaoRequest = {
  parcelaId: Guid
  dataSementeira: DateOnly
  /** Opcional. Por omissão: área da parcela × capital por hectare do produto. */
  capital?: number | null
}

export type PremioResponse = {
  puro: number
  margem: number
  imposto: number
  total: number
  /** Cálculo passo a passo, já em linguagem simples. */
  passos: string[]
}

export type FaseCotacaoResponse = {
  nome: string
  dataInicio: DateOnly
  dataFim: DateOnly
  pesoCapital: number
  valorMaximo: number
  gatilhoMm: number
  saidaMm: number
  mensagemSimples: string
  equivalenciaChuva: string
}

export type CotacaoResponse = {
  cultura?: Cultura | null
  elegivel: boolean
  motivosRecusa: string[]
  parcelaId: Guid
  dataSementeira: DateOnly
  dataAdesao: DateOnly
  prazoAdesaoAte: DateOnly | null
  produto: ProdutoResumoResponse | null
  estacao: EstacaoResponse | null
  distanciaEstacaoKm: number | null
  capital: number
  capitalExplicacao: string | null
  premio: PremioResponse | null
  fases: FaseCotacaoResponse[]
  /** Aviso de transparência pedido pela organização: mostrar sempre. */
  avisoRiscoBase: string
}

// ---------- Apólice ----------

export type CreateApoliceRequest = CreateCotacaoRequest

export type ApoliceResponse = {
  id: Guid
  numero: string
  parcelaId: Guid
  produtoId: Guid | null
  estacaoId: Guid | null
  capital: number
  dataSementeira: DateOnly
  estado: EstadoApolice
  estadoNome: string
  motivoRecusa: string | null
  premioPuro: number
  margem: number
  imposto: number
  premioTotal: number
  dataAdesao: DateOnly
  dataActivacao: DateOnly | null
}

// ---------- P2: acompanhamento, eventos, notificações, demo ----------

export type LeituraResponse = { data: DateOnly; milimetros: number; fonte: FonteDados }

export type AvaliacaoFaseResponse = {
  faseId: Guid
  nome: string
  dataInicio: DateOnly
  dataFim: DateOnly
  pesoCapital: number
  valorMaximo: number
  gatilhoMm: number
  saidaMm: number
  acumuladoMm: number
  diasComDados: number
  diasJanela: number
  estado: EstadoAvaliacaoFase
  estadoNome: string
  severidade: number
  valorCalculado: number
  explicacao: string
  passos: string[]
  leituras: LeituraResponse[]
}

export type IndemnizacaoResponse = {
  id: Guid
  valorCalculado: number
  estado: EstadoIndemnizacao
  estadoNome: string
  explicacao: string
  calculadaEm: DateTimeIso
}

export type AcompanhamentoResponse = {
  apolice: ApoliceResponse
  estacao: EstacaoResponse | null
  fases: AvaliacaoFaseResponse[]
  indemnizacao: IndemnizacaoResponse | null
}

export type EventoResponse = {
  id: Guid
  fonte: FonteDados
  tipo: TipoEvento
  provincia: Provincia | null
  descricao: string
  payloadJson: string
  recebidoEm: DateTimeIso
}

export type ChuvaRecebidaRequest = { estacaoId: Guid; data: DateOnly; milimetros: number; fonte: FonteDados }

export type ApoliceAvaliadaResponse = { apoliceId: Guid; numero: string; estado: EstadoApolice; fases: AvaliacaoFaseResponse[] }

export type IngestaoResponse = {
  eventoId: Guid
  eventoNovo: boolean
  estacaoId: Guid
  estacaoNome: string
  data: DateOnly
  milimetros: number
  fonte: FonteDados
  explicacaoSimples: string
  apolicesAvaliadas: ApoliceAvaliadaResponse[]
  notificacoesChuvaCriadas: number
}

export type NotificacaoResponse = {
  id: Guid
  agricultorId: Guid
  apoliceId: Guid | null
  tipo: TipoNotificacao
  tipoNome: string
  titulo: string
  mensagem: string
  lida: boolean
  criadaEm: DateTimeIso
}

export type DemoCenarioResponse = {
  cenario: string
  descricao: string
  proximoPasso: string
  agricultorId: Guid
  fazendaId: Guid
  parcelaId: Guid
  apolice: ApoliceResponse
  acompanhamento: AcompanhamentoResponse | null
}

export type LeituraEnviadaResponse = { dia: number; data: DateOnly; milimetros: number; eventoNovo: boolean }

export type DemoAvancarResponse = {
  cenario: string
  diaAtual: number
  diasNaFase: number
  leiturasEnviadas: LeituraEnviadaResponse[]
  acompanhamento: AcompanhamentoResponse
}

export type DemoRemocaoResponse = { agricultoresRemovidos: number }

/**
 * PROVISÓRIO: o backend ainda não publicou `explicacao` nem `painel/resumo`.
 * Formas mínimas acordadas para o ecrã; ajustar quando o contrato real chegar.
 */
export type ExplicacaoResponse = {
  apoliceId: Guid
  resumo: string
  passos: string[]
}

export type PainelResumoResponse = {
  apolicesActivas: number
  capitalSegurado: number
  premiosEmitidos: number
  indemnizacoesCalculadas: number
}

export type ProvinciaCatalogoApi = {
  codigo: Provincia
  nome: string
  capital: string
  latitude: number
  longitude: number
  suportada: boolean
  regiaoCodigo: string
  regiaoNome: string
  municipios: string[]
}

export type CatalogosProvinciasResponse = {
  versao: string
  provincias: ProvinciaCatalogoApi[]
}

export type CulturaCatalogoApi = {
  codigo: Cultura
  nome: string
  produtos: { id: Guid; nome: string; regiaoCodigo?: string | null; regiaoNome?: string | null; demo?: boolean }[]
}

export type LocalizacaoDto = {
  provincia: Provincia
  provinciaNome?: string
  municipio?: string | null
  latitude?: number | null
  longitude?: number | null
}

export type FazendaResponse = {
  id: Guid
  agricultorId: Guid
  nome: string
  areaHectares: number
  localizacao: LocalizacaoDto
}

export type CreateFazendaRequest = {
  agricultorId?: Guid | null
  nome: string
  areaHectares: number
  localizacao: {
    provincia: Provincia
    municipio: string
    latitude?: number | null
    longitude?: number | null
  }
}

export type CreateParcelaRequest = {
  fazendaId: Guid
  nome: string
  cultura: Cultura
  areaHectares: number
}

export type ZonaParcelaResponse = {
  provincia: Provincia
  provinciaNome: string
  estadoCobertura: string
  estadoCoberturaNome?: string
  podeContratar: boolean
  motivo?: string | null
  fontePrincipal?: string | null
}

export type ClimaApoliceResponse = {
  apoliceId: Guid
  fonteNome?: string | null
  limiteMm?: number | null
  dias: { data: DateOnly; milimetros: number | null; preliminar?: boolean }[]
}

export type PagamentoAgricultorResponse = {
  id: Guid
  referencia?: string | null
  valor: number
  estado: string
  estadoNome?: string
  canal?: string | null
  pagoEm?: DateTimeIso | null
}

export type AvaliacaoFonteGatilhoResponse = {
  fonteCodigo: string
  fonteNome: string
  chuvaMm: number
  diasComDados: number
  coberturaSuficiente: boolean
  disparouSeca: boolean
  disparouExcesso: boolean
  severidadeSeca: number
  severidadeExcesso: number
  detalhe: string
}

export type ResultadoGatilhoMultiFonteResponse = {
  gatilhoDisparado: boolean
  tipoEvento: 'AusenciaChuva' | 'ExcessoChuva' | 'Normal' | 'DadosInsuficientes' | string
  minimoFontesExigido: number
  fontesElegiveis: number
  fontesQueDispararam: number
  severidadeConsolidada: number
  valorIndemnizacaoEstimado: number
  fontes: AvaliacaoFonteGatilhoResponse[]
  passos: string[]
}

export type FaseGatilhoMultiFonteResponse = {
  faseId: Guid
  faseNome: string
  dataInicio: DateOnly
  dataFim: DateOnly
  capitalFase: number
  gatilhoSecaMm: number
  saidaSecaMm: number
  gatilhoExcessoMm: number
  saidaExcessoMm: number
  resultado: ResultadoGatilhoMultiFonteResponse
}

export type AvaliacaoMultiFonteApoliceResponse = {
  apoliceId: Guid
  apoliceNumero: string
  produtoNome: string
  capitalTotal: number
  minimoFontesExigido: number
  algumGatilhoDisparado: boolean
  indemnizacaoTotalEstimada: number
  fontesConfiguradas: string[]
  fases: FaseGatilhoMultiFonteResponse[]
  eventoSinistroId?: Guid | null
  mensagem?: string | null
}

export type SimularGatilhoMultiFonteRequest = {
  faseId?: Guid | null
  gatilhoExcessoMm?: number | null
  saidaExcessoMm?: number | null
  leituras?: { fonteCodigo: string; chuvaMm: number; diasComDados?: number | null }[] | null
  persistirEvento?: boolean
}
