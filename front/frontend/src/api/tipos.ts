/**
 * Tipos da API CadeLabs `/api/v1`.
 *
 * Parte 1 espelha os DTOs do backend (relidos em 12/12/2026). Parte 2 é o
 * CONTRATO PROPOSTO para o que o back ainda não tem (casos, indemnizações com
 * autorização, versões de parâmetros, auditoria, missões, fórmulas): o mock
 * implementa-o e docs/PENDENCIAS.md lista as diferenças.
 *
 * JSON: DateOnly = "YYYY-MM-DD"; DateTime = ISO 8601; decimal = número;
 * taxas/pesos são fracções (0.042 = 4,2%); enums chegam como texto.
 */

export type Guid = string
export type DataIso = string
export type InstanteIso = string

// ---------- Enums do back ----------

export type Cultura = 'Amendoim' | 'Arroz' | 'BatataDoce' | 'Feijao' | 'Mandioca' | 'Massambala' | 'Massango' | 'Milho' | 'Soja'
export type Provincia =
  | 'Bengo' | 'Benguela' | 'Bie' | 'Cabinda' | 'Cuando' | 'CuanzaNorte' | 'CuanzaSul' | 'Cubango' | 'Cunene'
  | 'Huambo' | 'Huila' | 'IcoloEBengo' | 'Luanda' | 'LundaNorte' | 'LundaSul' | 'Malanje' | 'Moxico'
  | 'MoxicoLeste' | 'Namibe' | 'Uige' | 'Zaire'
export type OrigemCoordenadas = 'Gps' | 'Informada' | 'PontoNoMapa'
export type FonteDados = 'Inamet' | 'Ggpen' | 'Simulada'
export type EstadoApolice = 'Cotada' | 'AguardaPagamento' | 'Activa' | 'Recusada' | 'Encerrada'
export type EstadoAvaliacaoFase = 'EmObservacao' | 'Fechada' | 'SuspensaDadosInsuficientes'
/** O back tem Calculada/PagaSimulada/SemDireito; Autorizada e Suspensa são do contrato proposto. */
export type EstadoIndemnizacao = 'Calculada' | 'Autorizada' | 'PagaSimulada' | 'SemDireito' | 'Suspensa'
export type TipoEvento = 'ChuvaDiaria' | 'AlertaSeca'
export type TipoNotificacao = 'ApoliceActiva' | 'ApoliceRecusada' | 'AlertaChuva' | 'Indemnizacao' | 'SemIndemnizacao' | 'Caso'
export type CenarioDemo = 'A' | 'B' | 'B2' | 'C'
export type VarianteRecusa = 'CulturaSemProduto' | 'ForaDoPrazo'

// ---------- Referência ----------

export type Opcao = { codigo: string; nome: string }

export type Estacao = { id: Guid; nome: string; provincia: Provincia; provinciaNome: string; latitude: number; longitude: number; fonte: FonteDados }

export type FaseCobertura = { id: Guid; nome: string; diaInicio: number; diaFim: number; pesoCapital: number; gatilhoMm: number; saidaMm: number }

export type Produto = {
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
  fases: FaseCobertura[]
}

export type ProdutoResumo = { id: Guid; nome: string; taxaPremio: number; capitalPorHectare: number }

// ---------- Cadastro ----------

export type Agricultor = { id: Guid; nome: string; email: string; nif: string; telefone: string | null }
export type CriarAgricultor = { nome: string; email: string; nif: string; telefone?: string | null }

export type Localizacao = {
  provincia: Provincia
  municipio: string
  comuna: string | null
  referencia: string | null
  latitude: number | null
  longitude: number | null
  precisaoMetros: number | null
  origem: OrigemCoordenadas | null
}

export type UnidadeArea = 'ha' | 'm2' | 'km2'
export type AreaOriginal = { valor: number; unidade: UnidadeArea; sigla: string; hectares: number; texto: string }
export type Fazenda = { id: Guid; agricultorId: Guid; nome: string; areaHectares: number; areaHa?: number; areaOriginal?: AreaOriginal; localizacao: Localizacao & { provinciaNome: string } }
export type CriarFazenda = { agricultorId: Guid; nome: string; areaHectares: number; localizacao: Localizacao }

export type ParcelaCultura = { id: Guid; cultura: Cultura; culturaNome: string; campanha: string; percentagemArea: number; areaHa: number; areaOriginal: AreaOriginal; temApolice: boolean }
export type Parcela = { id: Guid; fazendaId: Guid; nome: string; cultura: Cultura; culturaNome: string; areaHectares: number; areaHa?: number; areaOriginal?: AreaOriginal; campanha?: string; culturas?: ParcelaCultura[]; percentagemLivre?: number }
export type CriarParcela = { fazendaId: Guid; nome: string; cultura: Cultura; areaHectares: number }

// ---------- Cotação e apólice ----------

export type PedidoCotacao = { parcelaId: Guid; dataSementeira: DataIso; capital?: number | null }

export type Premio = { puro: number; margem: number; imposto: number; total: number; passos: string[] }

export type FaseCotacao = {
  nome: string
  dataInicio: DataIso
  dataFim: DataIso
  pesoCapital: number
  valorMaximo: number
  gatilhoMm: number
  saidaMm: number
  mensagemSimples: string
  equivalenciaChuva: string
}

export type Cotacao = {
  elegivel: boolean
  motivosRecusa: string[]
  parcelaId: Guid
  dataSementeira: DataIso
  dataAdesao: DataIso
  prazoAdesaoAte: DataIso | null
  produto: ProdutoResumo | null
  estacao: Estacao | null
  distanciaEstacaoKm: number | null
  capital: number
  capitalExplicacao: string | null
  premio: Premio | null
  fases: FaseCotacao[]
  avisoRiscoBase: string
}

export type Apolice = {
  id: Guid
  numero: string
  parcelaId: Guid
  produtoId: Guid | null
  estacaoId: Guid | null
  capital: number
  dataSementeira: DataIso
  estado: EstadoApolice
  estadoNome: string
  motivoRecusa: string | null
  premioPuro: number
  margem: number
  imposto: number
  premioTotal: number
  dataAdesao: DataIso
  dataActivacao: DataIso | null
}

export type Leitura = { data: DataIso; milimetros: number; fonte: FonteDados }

export type AvaliacaoFase = {
  faseId: Guid
  nome: string
  dataInicio: DataIso
  dataFim: DataIso
  pesoCapital: number
  valorMaximo: number
  gatilhoMm: number
  saidaMm: number
  indice?: 'AcumuladaMm' | 'Cdd' | 'Spi'
  indiceNome?: string
  valorIndice?: number | null
  unidadeIndice?: string
  acumuladoMm: number
  diasComDados: number
  diasJanela: number
  estado: EstadoAvaliacaoFase
  estadoNome: string
  severidade: number | null
  valorCalculado: number | null
  explicacao: string
  mensagemSimples: string
  passoResumo: string
  passos: string[]
  leituras: Leitura[]
}

export type Indemnizacao = {
  id: Guid
  valorCalculado: number
  estado: EstadoIndemnizacao
  estadoNome: string
  explicacao: string
  calculadaEm: InstanteIso
  /** O back devolve autorizadoEm/autorizadoPor/pagoEm; o cliente normaliza (api/adaptadores.ts). */
  autorizadaEm?: InstanteIso | null
  autorizadaPor?: string | null
  pagaEm?: InstanteIso | null
  motivoSuspensao?: string | null
}

/** PorActivar, Recusada, EmCurso, Suspensa, ComIndemnizacao, SemIndemnizacao. */
export type EstadoDecisao = 'PorActivar' | 'Recusada' | 'EmCurso' | 'Suspensa' | 'ComIndemnizacao' | 'SemIndemnizacao'

export type Decisao = { estado: EstadoDecisao; titulo: string; valor: number | null; mensagem: string; passos: string[]; indemnizacao: Indemnizacao | null }

export type FonteDadosResumo = { fonte: string; papel: string; quantidade: number; descricao: string }

export type ItemLinhaTempo = { quando: InstanteIso; tipo: string; fonte: string; descricao: string }

export type Explicacao = {
  apolice: Apolice
  produto: ProdutoResumo | null
  estacao: Estacao | null
  premio: Premio | null
  fases: AvaliacaoFase[]
  decisao: Decisao
  fontes: FonteDadosResumo[]
  linhaTempo: ItemLinhaTempo[]
}

// ---------- Eventos, notificações, painel, demo ----------

export type Evento = { id: Guid; fonte: FonteDados; tipo: TipoEvento; provincia: Provincia | null; descricao: string; payloadJson: string; recebidoEm: InstanteIso }

export type ChuvaInamet = { estacaoId: Guid; data: DataIso; milimetros: number }
export type AlertaGgpen = { provincia: Provincia; descricao: string; data: DataIso }

export type ApoliceAvaliada = { apoliceId: Guid; numero: string; estado: EstadoApolice; fases: AvaliacaoFase[] }

export type Ingestao = {
  eventoId: Guid
  eventoNovo: boolean
  estacaoId: Guid
  estacaoNome: string
  data: DataIso
  milimetros: number
  fonte: FonteDados
  acumuladoMudou: boolean
  explicacaoSimples: string
  apolicesAvaliadas: ApoliceAvaliada[]
  notificacoesChuvaCriadas: number
}

export type Alerta = { eventoId: Guid; eventoNovo: boolean; provincia: Provincia; provinciaNome: string; data: DataIso; descricao: string; apolicesNotificadas: number; nota: string }

export type Notificacao = {
  id: Guid
  agricultorId: Guid
  apoliceId: Guid | null
  tipo: TipoNotificacao
  tipoNome: string
  titulo: string
  mensagem: string
  lida: boolean
  criadaEm: InstanteIso
}

export type DecisaoResumo = { apoliceId: Guid; numeroApolice: string; estado: string; valor: number; explicacao: string; calculadaEm: InstanteIso }

export type PainelResumo = {
  apolicesPorEstado: Record<string, number>
  totalApolices: number
  ultimosEventos: Evento[]
  ultimasDecisoes: DecisaoResumo[]
  totalCalculado: number
  totalPagoSimulado: number
}

export type DemoCenario = {
  cenario: string
  descricao: string
  proximoPasso: string
  agricultorId: Guid
  fazendaId: Guid
  parcelaId: Guid
  apolice: Apolice
  explicacao: Explicacao
}

export type LeituraEnviada = { dia: number; data: DataIso; milimetros: number; eventoNovo: boolean; acumuladoMudou: boolean }

export type DemoAvancar = {
  cenario: string
  bloco: number
  totalBlocos: number
  diaAtual: number
  diasNaFase: number
  mensagem: string
  leiturasEnviadas: LeituraEnviada[]
  explicacao: Explicacao
}

export type DemoRemocao = { agricultoresRemovidos: number }

// ==========================================================================
// Parte 2: CONTRATO PROPOSTO (ainda não existe no back; implementado no mock)
// ==========================================================================

export type TipoCaso = 'ReclamacaoAgricultor' | 'AutorizarIndemnizacao' | 'QualidadeDados' | 'Vistoria'
export type EstadoCaso = 'Aberto' | 'EmAnalise' | 'AguardaAgricultor' | 'Decidido' | 'Fechado'
export type Prioridade = 'Alta' | 'Media' | 'Baixa'

export type MensagemCaso = { id: Guid; autor: 'Agricultor' | 'NOSSA' | 'Sistema' | 'Inspector'; nome: string; texto: string; quando: InstanteIso; visivelAgricultor: boolean }
export type DecisaoPossivel = { codigo: string; nome: string; exigeMotivo: boolean }
export type DecisaoCaso = { codigo: string; nome: string; motivo: string | null; quando: InstanteIso; por: string }

export type Caso = {
  id: Guid
  protocolo: string
  tipo: TipoCaso
  tipoNome: string
  estado: EstadoCaso
  prioridade: Prioridade
  titulo: string
  descricao: string
  agricultorId: Guid
  agricultorNome: string
  apoliceId: Guid | null
  numeroApolice: string | null
  criadoEm: InstanteIso
  actualizadoEm: InstanteIso
  mensagens: MensagemCaso[]
  decisao: DecisaoCaso | null
  decisoesPossiveis: DecisaoPossivel[]
}

export type CriarCaso = { agricultorId: Guid; apoliceId?: Guid | null; tipo: TipoCaso; titulo: string; descricao: string }
export type FiltroCasos = { agricultorId?: Guid; tipo?: TipoCaso; estado?: EstadoCaso; prioridade?: Prioridade }

export type IndemnizacaoDetalhe = Indemnizacao & { apoliceId: Guid; numeroApolice: string; agricultorId: Guid; agricultorNome: string; casoId: Guid | null }

export type ParametrosFase = { nome: string; diaInicio: number; diaFim: number; pesoCapital: number; gatilhoMm: number; saidaMm: number }

export type ParametrosProduto = {
  taxaPremio: number
  margemPercentual: number
  impostoPercentual: number
  capitalPorHectare: number
  prazoAdesaoDiasAposSementeira: number
  qualidadeMinimaDados: number
  limiteAutorizacaoAutomatica: number
  fases: ParametrosFase[]
}

export type VersaoProduto = { versao: number; publicadaEm: InstanteIso; publicadaPor: string; motivo: string; parametros: ParametrosProduto; apolicesNestaVersao: number; activa: boolean }

export type ImpactoParametros = {
  capitalExemplo: number
  premioExemploActual: number
  premioExemploProposto: number
  /** Prémios nulos quando o servidor só recalcula a indemnização das apólices contratadas. */
  porApolice: { apoliceId: Guid; numero: string; premioActual: number | null; premioProposto: number | null; indemnizacaoActual: number; indemnizacaoProposta: number }[]
  totalPremioActual: number | null
  totalPremioProposto: number | null
  totalIndemnizacaoActual: number
  totalIndemnizacaoProposta: number
  versaoActual: number
  apolicesNaVersaoActual: number
  aviso: string
}

export type RegistoAuditoria = { id: Guid; quando: InstanteIso; quem: string; perfil: string; accao: string; entidade: string; detalhe: string }

export type EstadoMissao = 'Atribuida' | 'EmCurso' | 'RelatorioEnviado'
export type Missao = {
  id: Guid
  codigo: string
  casoId: Guid | null
  apoliceId: Guid
  numeroApolice: string
  agricultorNome: string
  fazendaNome: string
  municipio: string
  provinciaNome: string
  motivo: string
  prazo: DataIso
  estado: EstadoMissao
  relatorio: RelatorioTecnico | null
}

export type RelatorioTecnico = {
  dataVisita: DataIso
  observacaoDirecta: string
  relatoAgricultor: string
  limitacoes: string
  conclusaoTecnica: string
  enviadoEm?: InstanteIso
  sincronizado?: boolean
}

export type Formula = { codigo: string; nome: string; formula: string; descricao: string; exemplo: string }
