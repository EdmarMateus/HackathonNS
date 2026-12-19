/* GERADO de docs/openapi.json por scripts/gerar-tipos-openapi.mjs — não editar à mão. Regenerar: npm run gerar:tipos */
/* CadeLabs.Api 1.0 · 430 schemas · 287 caminhos */

export interface AccaoDisponivelResponse {
  accao?: string | null
  rotulo?: string | null
  metodo?: string | null
  href?: string | null
}

export interface AceitacaoLoteResponse {
  lote?: LoteResponse | null
  relatorio?: RelatorioValidacaoLote | null
  ingestao?: IngestaoObservacoesResponse | null
  atribuicoesCriadas?: Array<string> | null
  trabalhoId?: string | null
  coberturaProvincia?: CoberturaProvinciaResponse | null
  jaImportado?: boolean
}

export interface AceitarPropostaRequest {
  aceitoCondicoes?: boolean
}

export interface AcompanhamentoResponse {
  inicio?: string
  fim?: string
  estado?: string | null
  diasPeriodo?: number
  diasComDados?: number
  acumuladoMm?: number
  normalMm?: number
  indicePct?: number
  nivel?: string | null
  limites?: Array<LimiteApolice> | null
  mensagem?: string | null
  serieDiaria?: Array<PontoSerieResponse> | null
}

export interface AcumulacaoLinhaResponse {
  codigo?: string | null
  nome?: string | null
  capital?: number
  contratos?: number
  limite?: number
  usoPct?: number
}

export interface AcumulacaoResponse {
  celulas?: Array<AcumulacaoLinhaResponse> | null
  regioes?: Array<AcumulacaoLinhaResponse> | null
}

export interface AcumuladoJanelaResponse {
  localId?: string
  fonteCodigo?: string | null
  inicio?: string
  fim?: string
  milimetros?: number | null
  diasComDado?: number
  diasEsperados?: number
  completudePct?: number
  completo?: boolean
  metodo?: string | null
}

export interface AgricultorListaItemResponse {
  id?: string
  nome?: string | null
  contacto?: string | null
  provincia?: string | null
  provinciaNome?: string | null
  municipio?: string | null
  fazendas?: number
  areaHa?: number
  apolicesActivas?: number
  ultimaActividade?: string
  estado?: string | null
}

export interface AgricultorListaItemResponsePaginaNumeradaResponse {
  itens?: Array<AgricultorListaItemResponse> | null
  pagina?: number
  tamanho?: number
  total?: number
}

export interface AgricultorResponse {
  id?: string
  nome?: string | null
  email?: string | null
  nif?: string | null
  telefone?: string | null
  fazendas?: Array<FazendaFichaResponse> | null
  apolices?: Array<ApoliceListaItemResponse> | null
  eventos?: Array<EventoListaItemResponse> | null
  casos?: Array<CasoResumoResponse> | null
}

export interface AjustePremio {
  codigo?: string | null
  descricao?: string | null
  factor?: number
}

export interface AlertaGgpenRequest {
  provincia?: Provincia
  descricao?: string | null
  data?: string
}

export interface AlertaResponse {
  eventoId?: string
  eventoNovo?: boolean
  provincia?: Provincia
  provinciaNome?: string | null
  data?: string
  descricao?: string | null
  apolicesNotificadas?: number
  nota?: string | null
}

export interface AlteracaoEndossoRequest {
  campo?: string | null
  antes?: string | null
  depois?: string | null
}

export interface AlteracaoEndossoResponse {
  campo?: string | null
  antes?: string | null
  depois?: string | null
}

export interface AlterarEstadoFonteRequest {
  activa?: boolean | null
  estado?: EstadoFonte | null
  papel?: PapelFonte | null
  motivo?: string | null
}

export interface AlterarPalavraPasseRequest {
  palavraPasseActual?: string | null
  palavraPasseNova?: string | null
}

export interface AlterarPapelAtribuicaoRequest {
  papel?: PapelFonte | null
  motivo?: string | null
  margemErroFonteId?: string | null
}

export interface AlterarParametroRequest {
  valor?: number | null
  estado?: EstadoParametro | null
  justificacao?: string | null
  origem?: string | null
  aprovadoPor?: string | null
  referenciaDocumento?: string | null
  validoDe?: string | null
  validoAte?: string | null
  motivo?: string | null
  origemTipo?: OrigemParametro | null
  metodo?: string | null
  periodoInicio?: string | null
  periodoFim?: string | null
  incertezaMin?: number | null
  incertezaMax?: number | null
}

/** Nenhuma = Condições-padrão · CapitalReduzido = Capital mais baixo (já não se oferece) · LimitesReduzidos = Limites de seca mais baixos · SoSeca = Cobrir só a seca (sem excesso de chuva) */
export type AlternativaPremio = "Nenhuma" | "CapitalReduzido" | "LimitesReduzidos" | "SoSeca"

export interface AlternativaResponse {
  codigo?: AlternativaPremio
  titulo?: string | null
  descricao?: string | null
  capital?: number
  limites?: Array<LimiteApolice> | null
  premioComercial?: number
  aPagar?: number
  taxaComercialPct?: number
  vendavel?: boolean
}

export interface AnexoResponse {
  id?: string
  dono?: DonoAnexo
  donoId?: string
  nomeFicheiro?: string | null
  tipoConteudo?: string | null
  tamanho?: number
  sha256?: string | null
  legenda?: string | null
  capturadoEm?: string | null
  latitude?: number | null
  longitude?: number | null
  carregadoPor?: string | null
  criadoEm?: string
  url?: string | null
  duplicado?: boolean
}

export interface AnoRisco {
  ano?: number
  mm?: number
  indicePct?: number
  nivel?: string | null
  taxa?: number
  comSatelite?: boolean
}

export interface ApoliceAvaliadaResponse {
  apoliceId?: string
  numero?: string | null
  estado?: EstadoApolice
  acompanhamento?: AcompanhamentoResponse | null
}

export interface ApoliceInicioResponse {
  id?: string
  referencia?: string | null
  numero?: string | null
  estadoCobertura?: EstadoCoberturaApolice
  estadoCoberturaNome?: string | null
  capital?: number
  vigencia?: VigenciaResponse | null
  moeda?: string | null
}

export interface ApoliceListaItemResponse {
  id?: string
  referencia?: string | null
  numero?: string | null
  agricultor?: RefResponse | null
  fazenda?: RefResponse | null
  parcela?: RefResponse | null
  provincia?: string | null
  produto?: ProdutoRefResponse | null
  capital?: number
  premio?: number
  vigencia?: VigenciaResponse | null
  estado?: EstadoApolice
  estadoNome?: string | null
  estadoCobertura?: EstadoCoberturaApolice
  estadoCoberturaNome?: string | null
  etapas?: Array<EtapaResponse> | null
  criadaEm?: string
  moeda?: string | null
}

export interface ApoliceListaItemResponsePaginaNumeradaResponse {
  itens?: Array<ApoliceListaItemResponse> | null
  pagina?: number
  tamanho?: number
  total?: number
}

export interface ApoliceRefResponse {
  id?: string
  numero?: string | null
}

export interface ApoliceResponse {
  id?: string
  numero?: string | null
  parcelaId?: string
  produtoId?: string | null
  estacaoId?: string | null
  capital?: number
  dataSementeira?: string
  estado?: EstadoApolice
  estadoNome?: string | null
  motivoRecusa?: string | null
  premioPuro?: number
  margem?: number
  imposto?: number
  premioTotal?: number
  dataAdesao?: string
  dataActivacao?: string | null
  parcelaCulturaId?: string | null
  cultura?: Cultura | null
  culturaNome?: string | null
  fonteTipo?: string | null
  distanciaFonteKm?: number | null
  localizacaoAproximada?: boolean
  regiaoCodigo?: string | null
  referencia?: string | null
  condicoes?: CondicoesApolice | null
  avisos?: Array<string> | null
  proximasAccoes?: Array<AccaoDisponivelResponse> | null
}

export interface ApolicesActivasPainelResponse {
  total?: number
  pctCarteira?: number
}

export interface AreaAgricolaItem {
  idExterno?: string | null
  nome?: string | null
  provincia?: Provincia
  usoSolo?: string | null
  latitudeMin?: number
  latitudeMax?: number
  longitudeMin?: number
  longitudeMax?: number
}

export interface AreaAgricolaResponse {
  id?: string
  idExterno?: string | null
  nome?: string | null
  provincia?: Provincia
  usoSolo?: string | null
  latitudeMin?: number
  latitudeMax?: number
  longitudeMin?: number
  longitudeMax?: number
  fonte?: string | null
  recebidoEm?: string
}

export interface AreaRequest {
  valor?: number
  unidade?: string | null
}

export interface AreaResponse {
  valor?: number
  unidade?: string | null
  sigla?: string | null
  hectares?: number
  texto?: string | null
}

export interface AreasAgricolasRequest {
  itens?: Array<AreaAgricolaItem> | null
}

/** Seca = Seca ou falta de chuva · ExcessoChuva = Excesso de chuva ou inundação · Pragas = Pragas ou doenças · Pagamento = Dúvida sobre o pagamento · Apolice = Dúvida sobre a apólice · DadosFazenda = Dados da fazenda ou da parcela · Reclamacao = Reclamação · Outro = Outro assunto */
export type AssuntoCaso = "Seca" | "ExcessoChuva" | "Pragas" | "Pagamento" | "Apolice" | "DadosFazenda" | "Reclamacao" | "Outro"

export interface AtribuicaoFonteResponse {
  id?: string
  regiaoClimatica?: RegiaoClimatica
  regiaoNome?: string | null
  provincia?: Provincia
  provinciaNome?: string | null
  fonteDadosId?: string
  fonteCodigo?: string | null
  fonteNome?: string | null
  papel?: PapelFonte
  prioridade?: number
  efectiva?: boolean
  regiaoValidada?: boolean
  nota?: string | null
}

export interface AtribuirMissaoCasoRequest {
  inspectorId?: string
  objectivo?: string | null
  prazo?: string
  parcelaId?: string | null
}

export interface AtribuirVistoriaRequest {
  inspectorId?: string
  dataLimite?: string
  instrucoes?: string | null
}

export interface AvaliarQualidadeRequest {
  fonteDadosId?: string | null
  localObservacaoId?: string | null
}

export interface BacktestRequest {
  localObservacaoId?: string
  fonteDadosId?: string
  anoInicio?: number
  anoFim?: number
  mesInicio?: number
  diaInicio?: number
  duracaoDias?: number
}

export interface CalculoPagamentoResponse {
  valorObservado?: number
  limite?: number
  unidade?: string | null
  valorCalculado?: number
  regraAplicada?: string | null
  versaoProduto?: number
  moeda?: string | null
}

export interface CalibracaoRequest {
  referenciaFonteDadosId?: string
  fonteDadosIds?: Array<string> | null
  regioes?: Array<RegiaoClimatica> | null
  inicio?: string
  fim?: string
}

export interface CamadaGeograficaResponse {
  id?: string
  nome?: string | null
  origem?: string | null
  hashSha256?: string | null
  numeroPoligonos?: number
  recebidoEm?: string
  recebidoPor?: string | null
  avisos?: Array<string> | null
  nova?: boolean
}

export interface CancelarMissaoRequest {
  motivo?: string | null
}

export interface CarteiraIndicadoresResponse {
  agricultoresUnicos?: number
  fazendas?: number
  parcelas?: number
  apolicesPorEstado?: {
    [chave: string]: number
  } | null
  capitalSegurado?: number
  premiosEmitidos?: number
  premiosRecebidosSimulados?: number
}

export interface CasoDetalheResponse {
  id?: string
  numero?: string | null
  tipo?: TipoCaso
  tipoNome?: string | null
  estado?: EstadoCaso
  estadoNome?: string | null
  prioridade?: PrioridadeCaso
  origem?: OrigemCaso
  assunto?: string | null
  descricao?: string | null
  agricultor?: PessoaRefResponse | null
  apoliceId?: string | null
  apoliceNumero?: string | null
  criadoEm?: string
  contexto?: ContextoCasoResponse | null
  linhaDoTempo?: Array<CasoEventoResponse> | null
  decisoesPossiveis?: Array<DecisaoPossivelResponse> | null
  motivoPrioridade?: string | null
  evidenciasGgpen?: Array<EventoResponse> | null
  notaGgpen?: string | null
  referencia?: string | null
  proximasAccoes?: Array<AccaoDisponivelResponse> | null
  prazoResposta?: string | null
  assuntoCodigo?: string | null
  classificacao?: string | null
  triadoEm?: string | null
  missaoId?: string | null
  etapas?: Array<EtapaResponse> | null
}

export interface CasoEventoResponse {
  id?: string
  autor?: string | null
  perfil?: PerfilActor
  texto?: string | null
  visivelAgricultor?: boolean
  tipo?: TipoEventoCaso
  em?: string
}

export interface CasoResumoResponse {
  id?: string
  numero?: string | null
  tipo?: TipoCaso
  tipoNome?: string | null
  estado?: EstadoCaso
  estadoNome?: string | null
  prioridade?: PrioridadeCaso
  origem?: OrigemCaso
  assunto?: string | null
  agricultor?: PessoaRefResponse | null
  apoliceId?: string | null
  apoliceNumero?: string | null
  criadoEm?: string
  motivoPrioridade?: string | null
  referencia?: string | null
}

export interface CasosIndicadoresResponse {
  abertos?: number
  porTipo?: {
    [chave: string]: number
  } | null
}

export interface CatalogosResponse {
  versao?: string | null
  catalogos?: {
    [chave: string]: Array<ItemCatalogoResponse>
  } | null
}

/** SecaSevera = Seca severa · SecaModerada = Seca moderada · SecaLigeira = Seca ligeira · Normal · ExcessoLigeiro = Excesso ligeiro · ExcessoModerado = Excesso moderado */
export type CenarioChuva = "SecaSevera" | "SecaModerada" | "SecaLigeira" | "Normal" | "ExcessoLigeiro" | "ExcessoModerado"

export type CenarioFluxo = "Seca" | "ExcessoChuva" | "Divergencia" | "SemActivacao" | "EventoDuplicado" | "FalhaDeDados"

export interface CheckInRequest {
  latitude?: number | null
  longitude?: number | null
  precisaoM?: number | null
}

export interface CheckInResponse {
  em?: string
  latitude?: number
  longitude?: number
  precisaoM?: number | null
  distanciaM?: number | null
  raioM?: number
  foraDoRaio?: boolean
  aviso?: string | null
}

export interface ChuvaInametRequest {
  estacaoId?: string | null
  data?: string
  milimetros?: number
  fonteTipo?: string | null
  fonteId?: string | null
  idExterno?: string | null
  observadoEm?: string | null
  temperaturaMinimaC?: number | null
  temperaturaMaximaC?: number | null
}

export interface ChuvaInicioResponse {
  acumuladoMm?: number | null
  diasComDados?: number
  diasJanela?: number
  fonte?: FonteClimaResponse | null
  aviso?: string | null
}

export interface CicloGeracaoResponse {
  hoje?: string
  janelasFechadas?: number
  gerados?: number
  jaExistiam?: number
  semDados?: number
  detalhes?: Array<string> | null
}

export interface ClienteApolice {
  agricultorId?: string
  nome?: string | null
  nif?: string | null
}

export interface ClimaApoliceResponse {
  apoliceId?: string
  serie?: Array<SerieDiariaPontoResponse> | null
  limite?: LimiteClimaResponse | null
  acumulado?: number | null
  diasComDados?: number
  diasJanela?: number
  fonte?: FonteClimaResponse | null
  ultimaActualizacao?: string | null
  aviso?: string | null
  estacaoNome?: string | null
  estacaoVirtual?: boolean
}

export interface ClimaIndicadoresResponse {
  estacoes?: Array<EstacaoQualidadeResponse> | null
  alertasGgpenActivos?: number
}

export interface ClimatologiaResponse {
  localId?: string
  fonteCodigo?: string | null
  pentadaDoAno?: number
  anoInicio?: number
  anoFim?: number
  anosComDado?: number
  mediaMm?: number | null
  percentis?: {
    [chave: string]: number
  } | null
  metodo?: string | null
  calculadaEm?: string
}

export interface CoberturaProvinciaResponse {
  provincia?: Provincia
  provinciaNome?: string | null
  estadoActual?: EstadoCobertura
  corTokenActual?: string | null
  estadoEstimado?: EstadoCobertura
  corTokenEstimado?: string | null
  explicacao?: string | null
}

export interface CoberturaResumoResponse {
  minimoParaVender?: EstadoCobertura
  porEstado?: {
    [chave: string]: number
  } | null
  provincias?: Array<ProvinciaCoberturaResponse> | null
  calculadoEm?: string
}

export interface CobrancaItemResponse {
  id?: string
  propostaId?: string
  propostaReferencia?: string | null
  agricultor?: RefResponse | null
  provincia?: string | null
  valor?: number
  referenciaPagamento?: string | null
  estado?: EstadoCobranca
  estadoNome?: string | null
  metodo?: MetodoPagamento | null
  pedidoEm?: string
  confirmadoEm?: string | null
  expiraEm?: string
  moeda?: string | null
}

export interface CobrancaItemResponsePaginaNumeradaResponse {
  itens?: Array<CobrancaItemResponse> | null
  pagina?: number
  tamanho?: number
  total?: number
}

export interface CodigoFaltaSuspeito {
  codigo?: string | null
  ocorrencias?: number
}

export interface ColunasMapeamento {
  estacao?: string | null
  data?: string | null
  hora?: string | null
  valor?: string | null
  ano?: string | null
  mes?: string | null
  latitude?: string | null
  longitude?: string | null
  altitude?: string | null
}

export interface ComparacaoFontesResponse {
  fonteA?: string | null
  fonteB?: string | null
  regiao?: RegiaoClimatica
  inicio?: string
  fim?: string
  locais?: Array<string> | null
  linhas?: Array<LinhaComparacaoResponse> | null
  resumo?: ResumoComparacaoResponse | null
  metodo?: string | null
  explicacao?: string | null
}

export interface ComplementoMissaoResponse {
  id?: string
  versaoRevista?: number
  aprovado?: boolean
  texto?: string | null
  revistoPor?: string | null
  revistoEm?: string
  respondidoEm?: string | null
  versaoResposta?: number | null
}

export interface CompletudeLocal {
  local?: string | null
  de?: string
  ate?: string
  diasEsperados?: number
  comValor?: number
  emFalta?: number
  ausentes?: number
  percentagem?: number
}

export interface CondicaoPagamento {
  codigo?: string | null
  descricao?: string | null
  cumprida?: boolean
  detalhe?: string | null
}

export interface CondicaoSubscricao {
  codigo?: string | null
  descricao?: string | null
  cumprida?: boolean | null
  mensagem?: string | null
}

export interface CondicoesApolice {
  cliente?: ClienteApolice | null
  parcela?: ParcelaApolice | null
  cultura?: Cultura
  campanha?: string | null
  periodoInicio?: string
  periodoFim?: string
  referencia?: ReferenciaClima | null
  normalMm?: number
  normalPeriodo?: string | null
  limites?: Array<LimiteApolice> | null
  alternativa?: AlternativaPremio
  capital?: number
  capitalExplicacao?: string | null
  premio?: DecomposicaoPremio | null
  perdaEsperada?: number
  desvioPadrao?: number
  frequencia?: number
  fontePrincipal?: string | null
  fonteConfirmacao?: string | null
  estadoConfirmacao?: EstadoConfirmacao
  contingencia?: Array<string> | null
  versoes?: VersoesApolice | null
  fonteComparacao?: string | null
  terreno?: TerrenoParcela | null
}

export interface ConfigMapeamento {
  codificacao?: string | null
  separador?: string | null
  decimal?: string | null
  linhasSaltar?: number
  layout?: LayoutTabela
  colunas?: ColunasMapeamento | null
  colunasDias?: string | null
  caminhoRegistos?: string | null
  formatoData?: string | null
  formatoHora?: string | null
  fusoHorario?: string | null
  horaInicioDia?: number
  dataDoValor?: DataDoValor
  unidade?: UnidadeValor
  codigosEmFalta?: Array<string> | null
  granularidade?: Granularidade
  acumulacao?: RegraAcumulacao
  versaoConjunto?: string | null
  qualidade?: QualidadeObservacao
  estacoes?: {
    [chave: string]: EstacaoMapeada
  } | null
}

export interface ConfirmarLocalRequest {
  motivo?: string | null
  latitude?: number | null
  longitude?: number | null
  provincia?: Provincia | null
}

export interface ConflitoObservacaoResponse {
  id?: string
  fonteCodigo?: string | null
  localCodigo?: string | null
  inicio?: string
  fim?: string
  milimetrosGravado?: number | null
  milimetrosNovo?: number | null
  versaoNova?: string | null
  hashOrigemNovo?: string | null
  linhaOrigemNovo?: string | null
  estado?: EstadoConflitoObservacao
  estadoNome?: string | null
  motivoResolucao?: string | null
  resolvidoPor?: string | null
  resolvidoEm?: string | null
  criadoEm?: string
}

export interface ConsensoResponse {
  provincia?: Provincia
  localCodigo?: string | null
  inicio?: string
  fim?: string
  pentadas?: Array<PentadaConsensoResponse> | null
}

export interface ContaPagamentoResponse {
  tipo?: TipoContaPagamento | null
  tipoNome?: string | null
  numero?: string | null
  validada?: boolean
  validadaEm?: string | null
  nota?: string | null
}

export interface ContactoMissaoResponse {
  missaoId?: string
  agricultorNome?: string | null
  telefone?: string | null
  aviso?: string | null
}

export interface ContagemFilaResponse {
  total?: number
  porTipo?: {
    [chave: string]: number
  } | null
  porPrioridade?: {
    [chave: string]: number
  } | null
  casosETriagem?: number
  geradoEm?: string
}

export interface ContextoCasoResponse {
  apolice?: ApoliceResponse | null
  acompanhamento?: AcompanhamentoResponse | null
  indemnizacao?: IndemnizacaoResponse | null
  eventosRelacionados?: Array<EventoResponse> | null
}

export interface CorrigirMapeamentoRequest {
  formato?: FormatoMapeamento | null
  config?: unknown
  configJson?: string | null
  estado?: EstadoMapeamento | null
  motivo?: string | null
}

export interface CotacaoResponse {
  elegivel?: boolean
  motivosRecusa?: Array<string> | null
  condicoes?: Array<CondicaoSubscricao> | null
  parcelaId?: string
  cultura?: Cultura
  culturaNome?: string | null
  parcelaCulturaId?: string | null
  percentagemArea?: number
  areaSeguradaHa?: number
  areaSegurada?: AreaResponse | null
  campanha?: string | null
  produto?: ProdutoResumoResponse | null
  periodo?: PeriodoResponse | null
  referencia?: ReferenciaResponse | null
  risco?: RiscoResponse | null
  normalMm?: number | null
  limites?: Array<LimiteApolice> | null
  capital?: number
  capitalPadrao?: number
  capitalExplicacao?: string | null
  premio?: DecomposicaoPremio | null
  alternativa?: AlternativaPremio
  alternativas?: Array<AlternativaResponse> | null
  avisoRiscoBase?: string | null
  avisos?: Array<string> | null
  areaDeclaradaHa?: number
  areaMedidaHa?: number | null
  terreno?: TerrenoParcela | null
  sinalGgpn?: SinalGgpn | null
}

export interface CreateAgricultorRequest {
  nome?: string | null
  email?: string | null
  nif?: string | null
  telefone?: string | null
}

export interface CreateCasoRequest {
  agricultorId?: string
  apoliceId?: string | null
  assunto?: string | null
  descricao?: string | null
  rascunho?: boolean | null
  assuntoCodigo?: AssuntoCaso | null
}

export interface CreateCotacaoRequest {
  parcelaId?: string
  capital?: number | null
  parcelaCulturaId?: string | null
  cultura?: Cultura | null
  produtoId?: string | null
  fonteAgua?: boolean
  alternativa?: AlternativaPremio
}

export interface CreateFazendaRequest {
  agricultorId?: string
  nome?: string | null
  areaHectares?: number | null
  localizacao?: LocalizacaoRequest | null
  area?: AreaRequest | null
}

export interface CreateParcelaRequest {
  fazendaId?: string
  nome?: string | null
  cultura?: Cultura | null
  areaHectares?: number | null
  area?: AreaRequest | null
  culturas?: Array<CulturaParcelaRequest> | null
  campanha?: string | null
  geometria?: unknown
  municipio?: string | null
  fonteAgua?: FonteAguaRequest | null
}

export interface CreatePropostaRequest {
  parcelaId?: string
  capital?: number | null
  parcelaCulturaId?: string | null
  cultura?: Cultura | null
  produtoId?: string | null
  fonteAgua?: boolean
  alternativa?: AlternativaPremio
}

export interface CriarEndossoRequest {
  motivo?: string | null
  alteracoes?: Array<AlteracaoEndossoRequest> | null
}

export interface CriarFonteRequest {
  codigo?: string | null
  nome?: string | null
  tipo?: TipoFonteDados | null
  resolucaoTemporal?: Granularidade | null
  licenca?: string | null
  justificacao?: string | null
}

export interface CriarMissaoRequest {
  tipo?: TipoMissao
  parcelaId?: string
  eventoSinistroId?: string | null
  inspectorId?: string
  dataLimite?: string
  instrucoes?: string | null
  objectivo?: string | null
}

export interface CriarUtilizadorRequest {
  email?: string | null
  nomeCompleto?: string | null
  perfil?: PerfilUtilizador
  palavraPasse?: string | null
}

/** Amendoim = Ginguba · Arroz · BatataDoce = Batata-doce · Feijao = Feijão · Mandioca · Massambala · Massango · Milho · Soja */
export type Cultura = "Amendoim" | "Arroz" | "BatataDoce" | "Feijao" | "Mandioca" | "Massambala" | "Massango" | "Milho" | "Soja"

export interface CulturaParcelaRequest {
  cultura?: Cultura
  percentagemArea?: number
}

export interface CulturaProvinciaResponse {
  codigo?: Cultura
  nome?: string | null
  pctSoloApto?: number
}

export interface CulturasProvinciaResponse {
  provincia?: Provincia
  provinciaNome?: string | null
  culturas?: Array<CulturaProvinciaResponse> | null
  aviso?: string | null
  estacoes?: Array<EstacaoProvinciaResponse> | null
}

export interface DadosEstadoResponse {
  geradoEm?: string
  pipeline?: Array<string> | null
  observacoesPorEstado?: {
    [chave: string]: number
  } | null
  conflitosPendentes?: number
  ultimaCalibracao?: string | null
  fontes?: Array<EstadoFonteDadosResponse> | null
  fontesActivas?: FontesActivasResponse | null
  periodosEmFalta?: number | null
  qualidadeMediaPct?: number | null
  qualidadePorProvincia?: Array<QualidadeProvinciaResponse> | null
  limiarQualidadeMinimoPct?: number | null
  janelaQualidadeDias?: number | null
}

export type DataDoValor = "InicioDoDia" | "FimDoDia"

export interface DecisaoCasoRequest {
  tipo?: TipoDecisaoCaso
  motivo?: string | null
}

export interface DecisaoEventoRequest {
  aprovar?: boolean
  motivo?: string | null
}

export interface DecisaoOperadorResponse {
  aprovar?: boolean
  motivo?: string | null
  operador?: string | null
  estadoAntes?: EstadoEventoSinistro
  estadoDepois?: EstadoEventoSinistro
  decididoEm?: string
}

export interface DecisaoPossivelResponse {
  tipo?: TipoDecisaoCaso
  rotulo?: string | null
  exigeMotivo?: boolean
}

export interface DecisaoQuarentenaRequest {
  confirmar?: boolean
  motivo?: string | null
}

export interface DecisaoResponse {
  estado?: string | null
  titulo?: string | null
  valor?: number | null
  mensagem?: string | null
  passos?: Array<string> | null
  indemnizacao?: IndemnizacaoResponse | null
}

export interface DecisaoResumoResponse {
  apoliceId?: string
  numeroApolice?: string | null
  estado?: string | null
  valor?: number
  explicacao?: string | null
  calculadaEm?: string
}

export interface DecomposicaoPremio {
  capital?: number
  perdaEsperada?: number
  desvioPadrao?: number
  lambda?: number
  premioPuro?: number
  premioRisco?: number
  encargosPct?: number
  premioComercial?: number
  ajustes?: Array<AjustePremio> | null
  valorAjustes?: number
  impostosPct?: number
  impostos?: number
  premioTotal?: number
  premioMinimo?: number
  minimoAplicado?: boolean
  aPagar?: number
  taxaComercialPct?: number
  taxaMaximaPct?: number
  passos?: Array<string> | null
  acimaDaTaxaMaxima?: boolean
}

export interface DefinirContaPagamentoRequest {
  tipo?: TipoContaPagamento
  numero?: string | null
}

export interface DefinirCulturasRequest {
  campanha?: string | null
  culturas?: Array<CulturaParcelaRequest> | null
}

export interface DefinirGeometriaRequest {
  geometria?: unknown
}

export interface DemoApoliceResponse {
  id?: string
  numero?: string | null
  parcelaId?: string
  parcela?: string | null
  agricultor?: string | null
  cultura?: Cultura
  campanha?: string | null
  inicio?: string
  fim?: string
  normalMm?: number
  estacao?: string | null
  capital?: number
  premio?: number
  avaliadaEm?: string
  chuva?: DemoChuvaResponse | null
  evento?: EventoSinistroResponse | null
  decisao?: string | null
  porque?: Array<string> | null
  notificacao?: DemoNotificacaoResponse | null
  duplicado?: boolean
  mensagem?: string | null
}

export interface DemoCarteiraItemResponse {
  codigo?: string | null
  agricultor?: string | null
  provincia?: string | null
  apoliceId?: string
  numero?: string | null
  estado?: EstadoApolice
  capital?: number
  indemnizacao?: number | null
  estadoEvento?: EstadoEventoSinistro | null
  nota?: string | null
}

export interface DemoCarteiraResponse {
  apolices?: number
  mensagem?: string | null
  itens?: Array<DemoCarteiraItemResponse> | null
}

export interface DemoCenarioResponse {
  codigo?: CenarioChuva
  nome?: string | null
  pct?: number
}

export interface DemoChuvaResponse {
  fonte?: string | null
  cenario?: string | null
  totalMm?: number
  pctNormal?: number
  dias?: number
  diasEmFalta?: number
}

export interface DemoFluxoResponse {
  cenario?: string | null
  proposta?: PropostaResponse | null
  apolice?: ApoliceResponse | null
  evento?: EventoSinistroResponse | null
  mensagem?: string | null
  eventos?: Array<EventoSinistroResponse> | null
}

export interface DemoNotificacaoResponse {
  titulo?: string | null
  mensagem?: string | null
}

export interface DemoParcelaResponse {
  id?: string
  nome?: string | null
  agricultor?: string | null
  fazenda?: string | null
  provincia?: Provincia
  cultura?: Cultura
  areaHectares?: number
}

export interface DemoRemocaoResponse {
  agricultoresRemovidos?: number
}

export interface DemoReporResponse {
  apolicesRemovidas?: number
}

export interface DemoSessaoResponse {
  parcelas?: Array<DemoParcelaResponse> | null
  cenarios?: Array<DemoCenarioResponse> | null
  apolices?: Array<DemoApoliceResponse> | null
}

export interface DistribuicaoCulturaResponse {
  cultura?: string | null
  nome?: string | null
  fazendas?: number
  pct?: number
}

export interface DistribuicaoPainelResponse {
  porProvincia?: Array<DistribuicaoProvinciaResponse> | null
  porCultura?: Array<DistribuicaoCulturaResponse> | null
  filtros?: FiltrosPainelResponse | null
  geradoEm?: string
  moeda?: string | null
}

export interface DistribuicaoProvinciaResponse {
  codigo?: string | null
  nome?: string | null
  agricultores?: number
  fazendas?: number
  areaHa?: number
  apolicesActivas?: number
  capitalSegurado?: number
  premios?: number
  indemnizacoes?: number
  sinistralidadePct?: number | null
}

/** Missao = Missão · Caso */
export type DonoAnexo = "Missao" | "Caso"

export interface EcraApoliceResponse {
  apolice?: ApoliceResponse | null
  proposta?: PropostaResponse | null
  parcela?: ParcelaResponse | null
  fazenda?: FazendaResponse | null
  pagamentos?: PagamentosApoliceResponse | null
  eventos?: Array<EventoSinistroResponse> | null
  resumoExplicacao?: DecisaoResponse | null
  avisos?: Array<string> | null
  proximasAccoes?: Array<AccaoDisponivelResponse> | null
}

export interface EcraPainelGestorResponse {
  resumo?: PainelResumoResponse | null
  indicadores?: IndicadoresResponse | null
  cobertura?: CoberturaResumoResponse | null
  monitorizacao?: MonitorizacaoResponse | null
  eventosEmRevisao?: Array<EventoSinistroResponse> | null
  parametrosPendentes?: ParametrosPendentesResumoResponse | null
  missoesAbertas?: Array<MissaoResponse> | null
  avisosParametrosIlustrativos?: Array<string> | null
  exposicao?: ExposicaoCarteiraResponse | null
  alertas?: Array<string> | null
}

export interface EndossoResponse {
  id?: string
  apoliceId?: string
  numero?: number
  motivo?: string | null
  alteracoes?: Array<AlteracaoEndossoResponse> | null
  registadoPor?: string | null
  registadoEm?: string
}

export interface EntrarRequest {
  email?: string | null
  palavraPasse?: string | null
}

export interface ErroImportacaoResponse {
  linha?: number
  motivo?: string | null
}

/** Global · Produto · Regiao = Região */
export type EscopoParametro = "Global" | "Produto" | "Regiao"

export interface EstacaoMapeada {
  codigo?: string | null
  tipo?: TipoLocalObservacao
  latitude?: number | null
  longitude?: number | null
  altitude?: number | null
  provincia?: Provincia | null
}

export interface EstacaoNossaResponse {
  id?: string
  codigo?: string | null
  latitude?: number
  longitude?: number
  altitude?: number | null
  provincia?: Provincia | null
  regiao?: RegiaoClimatica | null
  estado?: EstadoLocalObservacao
  estadoNome?: string | null
  fundidaEmId?: string | null
  motivoEstado?: string | null
}

export interface EstacaoProvinciaResponse {
  nome?: string | null
  latitude?: number
  longitude?: number
  virtual?: boolean
}

export interface EstacaoQualidadeResponse {
  id?: string
  nome?: string | null
  provincia?: string | null
  ultimaLeitura?: string | null
  diasComDadosJanelaActual?: number
  diasJanela?: number
  qualidade?: string | null
}

export interface EstacaoResponse {
  id?: string
  nome?: string | null
  provincia?: Provincia
  provinciaNome?: string | null
  latitude?: number
  longitude?: number
  fonte?: OrigemDados
  codigo?: string | null
  tipo?: string | null
  demo?: boolean
  simulada?: boolean
  regiaoCodigo?: string | null
  regiaoNome?: string | null
  virtual?: boolean
}

export interface EstacaoZonaResponse {
  id?: string
  codigo?: string | null
  latitude?: number
  longitude?: number
  estado?: EstadoLocalObservacao
  primeiraData?: string | null
  ultimaData?: string | null
  anosDeSerie?: number
  completudePct?: number
  suspeitosPct?: number
  conta?: boolean
  motivos?: Array<string> | null
  dentroDoPoligono?: boolean | null
}

/** Cotada · AguardaPagamento = A aguardar pagamento · Activa · Recusada · Encerrada · Arquivada = Arquivada (modelo anterior) */
export type EstadoApolice = "Cotada" | "AguardaPagamento" | "Activa" | "Recusada" | "Encerrada" | "Arquivada"

export type EstadoCalibracao = "Rascunho" | "Homologada"

/** Aberto · EmAnalise = Em análise · AguardaInformacao = A aguardar informação · Decidido · Concluido = Concluído · Rascunho */
export type EstadoCaso = "Aberto" | "EmAnalise" | "AguardaInformacao" | "Decidido" | "Concluido" | "Rascunho"

/** SemDados = Sem dados · SoGrelha = Só grelha de satélite · EstacaoParcial = Estação com série (parcial) · Calibrada */
export type EstadoCobertura = "SemDados" | "SoGrelha" | "EstacaoParcial" | "Calibrada"

/** Activa · AguardaPremio = A aguardar prémio · AguardaInicio = A aguardar início · Expirada */
export type EstadoCoberturaApolice = "Activa" | "AguardaPremio" | "AguardaInicio" | "Expirada"

/** Pendente · Paga · Expirada · Excepcao = Excepção */
export type EstadoCobranca = "Pendente" | "Paga" | "Expirada" | "Excepcao"

/** Confirmada · Divergente · Indisponivel = Indisponível */
export type EstadoConfirmacao = "Confirmada" | "Divergente" | "Indisponivel"

/** Pendente · FicouGravado = Ficou o valor gravado · FicouNovo = Ficou o valor novo · Rejeitado = Ambos rejeitados */
export type EstadoConflitoObservacao = "Pendente" | "FicouGravado" | "FicouNovo" | "Rejeitado"

export type EstadoConsensoJanela = "Concordante" | "Divergente" | "Preliminar"

/** Avaliacao = Em avaliação · Confirmado · EmRevisao = Em revisão · Aprovado · Rejeitado · Pago · Suspenso */
export type EstadoEventoSinistro = "Avaliacao" | "Confirmado" | "EmRevisao" | "Aprovado" | "Rejeitado" | "Pago" | "Suspenso"

/** Quarentena · Sombra · Provisoria = Provisória · Homologada */
export type EstadoFonte = "Quarentena" | "Sombra" | "Provisoria" | "Homologada"

export interface EstadoFonteDadosResponse {
  fonteDadosId?: string
  codigo?: string | null
  nome?: string | null
  papel?: PapelFonte
  papelNome?: string | null
  estado?: EstadoFonte
  activa?: boolean
  ultimaIngestao?: string | null
  diasSemDados?: number | null
  frescura?: string | null
  saude?: SaudeDados
  saudeNome?: string | null
  completudePct?: number
  locaisComDados?: number
  estadoCalibracao?: string | null
  motivos?: Array<string> | null
}

/** Calculada · PagaSimulada = Paga (simulação) · SemDireito = Sem direito · AguardaAutorizacao = A aguardar autorização · Autorizada · Suspensa */
export type EstadoIndemnizacao = "Calculada" | "PagaSimulada" | "SemDireito" | "AguardaAutorizacao" | "Autorizada" | "Suspensa"

/** PorValidar = Por validar · Validado · Suspensa · Fundida */
export type EstadoLocalObservacao = "PorValidar" | "Validado" | "Suspensa" | "Fundida"

/** Vendavel = Vendável · AcimaTaxaMaxima = Acima da taxa máxima · RevisaoTecnica = Revisão técnica · DadosInsuficientes = Dados insuficientes */
export type EstadoLocalizacao = "Vendavel" | "AcimaTaxaMaxima" | "RevisaoTecnica" | "DadosInsuficientes"

/** Recebido · EmQuarentena = Em quarentena · Validado · Rejeitado · Aceite · Revertido */
export type EstadoLote = "Recebido" | "EmQuarentena" | "Validado" | "Rejeitado" | "Aceite" | "Revertido"

export type EstadoMapeamento = "Rascunho" | "Homologado"

export type EstadoMargem = "Proposta" | "Homologada"

/** Atribuida = Atribuída · EmCurso = Em curso · Concluida = Concluída · Cancelada */
export type EstadoMissao = "Atribuida" | "EmCurso" | "Concluida" | "Cancelada"

export type EstadoPacote = "Recebido" | "Validado" | "Aceite"

/** AAutorizar = A autorizar · Reservada · Enviada · Recebida · Rejeitada · Excepcao = Excepção */
export type EstadoPagamentoIndemnizacao = "AAutorizar" | "Reservada" | "Enviada" | "Recebida" | "Rejeitada" | "Excepcao"

export type EstadoPagamentoPremio = "Pendente" | "Confirmado" | "Falhado"

/** Ilustrativo · Provisorio = Provisório · Calibrado · Oficial */
export type EstadoParametro = "Ilustrativo" | "Provisorio" | "Calibrado" | "Oficial"

/** PorIniciar = Por iniciar · EmCurso = Em curso · Concluido = Concluído */
export type EstadoPasso = "PorIniciar" | "EmCurso" | "Concluido"

/** Cotada · Aceite = Condições aceites · PremioPendente = Prémio pendente · ProntaAEmitir = Pronta a emitir · Emitida · Recusada · Expirada · Arquivada = Arquivada (modelo anterior) */
export type EstadoProposta = "Cotada" | "Aceite" | "PremioPendente" | "ProntaAEmitir" | "Emitida" | "Recusada" | "Expirada" | "Arquivada"

/** Valida = Válida · Suspeita · Rejeitada */
export type EstadoQualidadeObservacao = "Valida" | "Suspeita" | "Rejeitada"

/** Rascunho · Enviado · ComplementoPedido = Complemento pedido · Aprovado */
export type EstadoRelatorioMissao = "Rascunho" | "Enviado" | "ComplementoPedido" | "Aprovado"

/** Concorda · NaoConcorda = Não concorda · SemDados = Sem dados */
export type EstadoSinalGgpn = "Concorda" | "NaoConcorda" | "SemDados"

/** Pendente · EmCurso = Em curso · Concluido = Concluído · Falhou · Cancelado */
export type EstadoTrabalho = "Pendente" | "EmCurso" | "Concluido" | "Falhou" | "Cancelado"

export type EstadoUtilizador = "Activo" | "Bloqueado" | "Desactivado"

export type EstadoVersao = "Preliminar" | "Final"

export type EstadoVisita = "Proposta" | "Confirmada" | "Reagendada" | "Recusada"

/** PorAtribuir = À espera de inspector · PorMarcar = Inspector atribuído, visita por marcar · DataProposta = Data da visita proposta · Marcada = Visita marcada · EmCurso = Visita em curso · EmAnalise = Relatório em análise · Aprovada = Dados validados */
export type EstadoVistoria = "PorAtribuir" | "PorMarcar" | "DataProposta" | "Marcada" | "EmCurso" | "EmAnalise" | "Aprovada"

export interface EtapaResponse {
  codigo?: string | null
  nome?: string | null
  estado?: string | null
  em?: string | null
  textoCliente?: string | null
  textoStaff?: string | null
}

export interface EuResponse {
  id?: string | null
  email?: string | null
  nomeCompleto?: string | null
  perfil?: PerfilUtilizador
  agricultorId?: string | null
  permissoes?: Array<string> | null
}

export interface EventoAgricultorResponse {
  id?: string
  referencia?: string | null
  janelaInicio?: string
  janelaFim?: string
  estado?: EstadoEventoSinistro
  estadoNome?: string | null
  chuvaMm?: number
  limiteMm?: number | null
  direccao?: string | null
  nivel?: number | null
  valorCalculado?: number
  moeda?: string | null
  fonte?: string | null
  medidoEm?: string | null
  pagamento?: PagamentoAgricultorResponse | null
  campanha?: string | null
  indicePct?: number | null
  nivelNome?: string | null
  jaPago?: number
}

export interface EventoAgricultorResponsePaginaNumeradaResponse {
  itens?: Array<EventoAgricultorResponse> | null
  pagina?: number
  tamanho?: number
  total?: number
}

export interface EventoListaItemResponse {
  id?: string
  referencia?: string | null
  apoliceId?: string
  apoliceReferencia?: string | null
  apoliceNumero?: string | null
  agricultor?: RefResponse | null
  provincia?: string | null
  produto?: ProdutoRefResponse | null
  janelaInicio?: string
  janelaFim?: string
  chuvaMm?: number
  normalMm?: number
  nivel?: number | null
  valorCalculado?: number
  estado?: EstadoEventoSinistro
  estadoNome?: string | null
  consenso?: EstadoConsensoJanela | null
  criadoEm?: string
  moeda?: string | null
  indicePct?: number | null
  campanha?: string | null
  tipo?: TipoEventoIndice | null
  alertaRiscoBase?: string | null
  motivo?: string | null
}

export interface EventoListaItemResponsePaginaNumeradaResponse {
  itens?: Array<EventoListaItemResponse> | null
  pagina?: number
  tamanho?: number
  total?: number
}

export interface EventoResponse {
  id?: string
  fonte?: OrigemDados
  tipo?: TipoEvento
  provincia?: Provincia | null
  descricao?: string | null
  payloadJson?: string | null
  recebidoEm?: string
}

export interface EventoSegurancaResponse {
  id?: string
  em?: string
  tipo?: TipoEventoSeguranca
  utilizadorId?: string | null
  emailMascarado?: string | null
  actor?: string | null
  ip?: string | null
  userAgent?: string | null
  correlationId?: string | null
  detalhe?: string | null
}

export interface EventoSinistroResponse {
  id?: string
  apoliceId?: string
  janelaInicio?: string
  janelaFim?: string
  versaoRegra?: number
  chaveIdempotencia?: string | null
  estado?: EstadoEventoSinistro
  estadoNome?: string | null
  fonte?: string | null
  fonteVersao?: string | null
  medidoEm?: string | null
  chuvaMm?: number
  normalMm?: number
  nivel?: number | null
  valorCalculado?: number
  limitrofe?: boolean
  passos?: Array<string> | null
  motivos?: Array<string> | null
  decisoes?: Array<DecisaoOperadorResponse> | null
  pagoEm?: string | null
  referenciaPagamento?: string | null
  duplicado?: boolean
  referencia?: string | null
  avisos?: Array<string> | null
  indicePct?: number | null
  regra?: string | null
  ordemPagamentoEm?: string | null
  origemDados?: string | null
  campanha?: string | null
  tipo?: TipoEventoIndice | null
  nivelNome?: string | null
  consenso?: EstadoConsensoJanela | null
  condicoes?: Array<CondicaoPagamento> | null
  sinalGgpn?: SinalGgpn | null
  fontes?: Array<FonteComparadaResponse> | null
  qualidade?: QualidadeIndice | null
  jaPago?: number
  hashDados?: string | null
  extraidoEm?: string | null
  prazoPagamento?: string | null
  alertaRiscoBase?: string | null
  proximasAccoes?: Array<AccaoDisponivelResponse> | null
}

export interface EvidenciaEventoResponse {
  eventoId?: string
  apoliceId?: string
  apoliceNumero?: string | null
  janelaInicio?: string
  janelaFim?: string
  versaoRegra?: number
  chaveIdempotencia?: string | null
  estado?: EstadoEventoSinistro
  fonte?: string | null
  fonteVersao?: string | null
  medidoEm?: string | null
  origemDados?: string | null
  chuvaMm?: number
  normalMm?: number
  pctNormal?: number | null
  nivel?: number | null
  valorCalculado?: number
  limitrofe?: boolean
  entradas?: unknown
  passos?: Array<string> | null
  motivos?: Array<string> | null
  decisoes?: Array<DecisaoOperadorResponse> | null
  auditoria?: Array<PassoAuditoriaResponse> | null
  reproduzir?: string | null
  dados?: unknown
  hashDados?: string | null
}

export interface EvolucaoPainelResponse {
  meses?: number
  serie?: Array<PontoEvolucaoResponse> | null
  totalEmitidos?: number
  totalRecebidos?: number
  filtros?: FiltrosPainelResponse | null
  geradoEm?: string
  moeda?: string | null
}

export interface ExplicacaoCadeiaResponse {
  tipo?: string | null
  id?: string
  medido?: MedidoResponse | null
  regra?: string | null
  parametros?: Array<ParametroUsadoResponse> | null
  resultado?: ResultadoCadeiaResponse | null
  sensibilidade?: Array<SensibilidadeResponse> | null
  margemErro?: MargemErroResponse | null
  avisoRiscoBase?: string | null
  texto?: string | null
}

export interface ExplicacaoResponse {
  apolice?: ApoliceResponse | null
  produto?: ProdutoResumoResponse | null
  estacao?: EstacaoResponse | null
  premio?: PremioResponse | null
  acompanhamento?: AcompanhamentoResponse | null
  decisao?: DecisaoResponse | null
  fontes?: Array<FonteDadosResponse> | null
  linhaTempo?: Array<LinhaTempoResponse> | null
  indemnizacao?: IndemnizacaoResponse | null
}

export interface ExposicaoCarteiraResponse {
  apolicesActivas?: number
  capitalExpostoAoa?: number
  premiosActivosAoa?: number
  perdaMaximaAoa?: number
  indemnizacoesPendentesAoa?: number
  janelasAbertas?: number
  janelasFechadasSemEvento?: number
}

/** PorIniciar = Por iniciar · EmCurso = Em curso · EmConsolidacao = À espera da consolidação · AguardaDados = À espera de dados · Final = Terminado · Contingencia = Com a fonte de confirmação */
export type FaseIndice = "PorIniciar" | "EmCurso" | "EmConsolidacao" | "AguardaDados" | "Final" | "Contingencia"

export interface FazendaFichaResponse {
  fazenda?: FazendaResponse | null
  parcelas?: Array<ParcelaResponse> | null
}

export interface FazendaResponse {
  id?: string
  agricultorId?: string
  nome?: string | null
  areaHectares?: number
  localizacao?: LocalizacaoResponse | null
  areaHa?: number
  areaOriginal?: AreaResponse | null
}

export interface FazendasPainelResponse {
  total?: number
  provincias?: number
}

export interface FeatureCoberturaResponse {
  type?: string | null
  geometry?: unknown
  properties?: {
    [chave: string]: unknown
  } | null
}

export interface FicheiroDadosResumoResponse {
  hash?: string | null
  nome?: string | null
  contrato?: string | null
  recebidoEm?: string
  recebidoPor?: string | null
  tamanhoBytes?: number
  usoPermitido?: UsoPermitido
  usoPermitidoNome?: string | null
}

export interface FicheiroDadosResumoResponsePaginaNumeradaResponse {
  itens?: Array<FicheiroDadosResumoResponse> | null
  pagina?: number
  tamanho?: number
  total?: number
}

export interface FicheiroPacoteResponse {
  caminho?: string | null
  pasta?: string | null
  provincia?: Provincia | null
  loteId?: string
  hashSha256?: string | null
}

export interface FicheiroPreviaResponse {
  nome?: string | null
  hash?: string | null
  linhas?: number
  tamanhoBytes?: number
  licenca?: UsoPermitido
}

export interface FiltrosPainelResponse {
  campanha?: string | null
  provincia?: string | null
  cultura?: string | null
}

export interface FonteAguaRequest {
  tipo?: TipoFonteAgua
  todoOAno?: boolean | null
}

export interface FonteAguaResponse {
  tipo?: TipoFonteAgua
  tipoNome?: string | null
  todoOAno?: boolean | null
}

export interface FonteAtrasadaResponse {
  codigo?: string | null
  nome?: string | null
  atrasoHoras?: number
}

export interface FonteClimaResponse {
  codigo?: string | null
  nome?: string | null
  papel?: string | null
  resolucao?: string | null
}

export interface FonteComparadaResponse {
  papel?: string | null
  fonte?: string | null
  indicePct?: number | null
  nivel?: string | null
}

export interface FonteDadosResponse {
  fonte?: string | null
  papel?: string | null
  quantidade?: number
  descricao?: string | null
}

export interface FonteResponse {
  id?: string
  codigo?: string | null
  nome?: string | null
  tipo?: TipoFonteDados
  papel?: PapelFonte
  estado?: EstadoFonte
  activa?: boolean
  resolucaoTemporal?: Granularidade
  licenca?: string | null
  custoNota?: string | null
  justificacao?: string | null
  tipoAdapter?: string | null
  configJson?: string | null
  resumo?: string | null
}

export interface FontesActivasResponse {
  activas?: number
  total?: number
  atrasadas?: Array<FonteAtrasadaResponse> | null
}

/** Csv = CSV · Json = JSON · Canonico = Canónico (observacao_v1) */
export type FormatoMapeamento = "Csv" | "Json" | "Canonico"

export interface FormulasIndicadoresResponse {
  sinistralidade?: string | null
  taxaIndemnizacao?: string | null
  capitalSegurado?: string | null
  qualidadeDados?: string | null
}

export interface GerarEventoRequest {
  apoliceId?: string
}

/** Diaria = Diária · Pentada = Pêntada · Decada = Década · Mensal */
export type Granularidade = "Diaria" | "Pentada" | "Decada" | "Mensal"

export interface ImpedimentoVisitaRequest {
  tipo?: TipoImpedimento
  descricao?: string | null
}

export interface ImpedimentoVisitaResponse {
  tipo?: TipoImpedimento
  tipoNome?: string | null
  descricao?: string | null
  em?: string
}

export interface ImportacaoEstacoesResponse {
  lidas?: number
  criadas?: number
  actualizadas?: number
  erros?: Array<ErroImportacaoResponse> | null
  nota?: string | null
}

export interface ImportacaoParametrosResponse {
  gravado?: boolean
  valida?: boolean
  linhas?: number
  alteradas?: number
  resultado?: Array<LinhaImportacaoParametroResponse> | null
  modo?: string | null
}

export interface ImportacaoRecebidaResponse {
  hash?: string | null
  nome?: string | null
  tamanhoBytes?: number
  tipo?: string | null
  usoPermitido?: UsoPermitido
  ficheiroNovo?: boolean
  trabalho?: TrabalhoResponse | null
}

export interface IndemnizacaoInicioResponse {
  valor?: number
  estado?: string | null
  estadoNome?: string | null
  pagamentoReferencia?: string | null
  moeda?: string | null
}

export interface IndemnizacaoListaResponse {
  id?: string
  apolice?: ApoliceRefResponse | null
  agricultor?: PessoaRefResponse | null
  valorCalculado?: number
  estado?: EstadoIndemnizacao
  estadoNome?: string | null
  autorizadoPor?: string | null
  autorizadoEm?: string | null
  pagoEm?: string | null
  explicacao?: string | null
  calculadaEm?: string
}

export interface IndemnizacaoResponse {
  id?: string
  valorCalculado?: number
  estado?: EstadoIndemnizacao
  estadoNome?: string | null
  explicacao?: string | null
  calculadaEm?: string
  autorizadoPor?: string | null
  autorizadoEm?: string | null
  pagoEm?: string | null
}

export interface IndemnizacoesPainelResponse {
  total?: number
  pagamentos?: number
  moeda?: string | null
}

export interface IndicadoresResponse {
  referencia?: ReferenciaIndicadoresResponse | null
  carteira?: CarteiraIndicadoresResponse | null
  sinistros?: SinistrosIndicadoresResponse | null
  clima?: ClimaIndicadoresResponse | null
  casos?: CasosIndicadoresResponse | null
  porProvincia?: Array<ProvinciaIndicadoresResponse> | null
  formulas?: FormulasIndicadoresResponse | null
}

export interface IndiceApoliceResponse {
  apoliceId?: string
  campanha?: string | null
  inicio?: string
  fim?: string
  fase?: FaseIndice
  faseNome?: string | null
  provisorio?: boolean
  frase?: string | null
  indicePct?: number | null
  nivel?: string | null
  normalMm?: number
  limites?: Array<LimiteApolice> | null
  serie?: Array<PontoIndiceResponse> | null
  fonte?: string | null
  fonteConfirmacao?: string | null
  confirmacaoPct?: number | null
  qualidade?: QualidadeIndice | null
  determinacaoEm?: string
  demonstracao?: boolean
  nota?: string | null
  sinalGgpn?: SinalGgpn | null
}

export interface IndiceVegetacaoItem {
  idExterno?: string | null
  indice?: string | null
  data?: string
  valor?: number
  anomalia?: number | null
  resolucaoMetros?: number
  provincia?: Provincia | null
  parcelaId?: string | null
}

export interface IndiceVegetacaoResponse {
  id?: string
  idExterno?: string | null
  indice?: string | null
  data?: string
  valor?: number
  anomalia?: number | null
  resolucaoMetros?: number
  provincia?: Provincia | null
  parcelaId?: string | null
  fonte?: string | null
  recebidoEm?: string
  nota?: string | null
}

export interface IndicesVegetacaoRequest {
  itens?: Array<IndiceVegetacaoItem> | null
}

export interface IngestaoObservacoesResponse {
  hashOrigem?: string | null
  ficheiroNovo?: boolean
  lidas?: number
  gravadas?: number
  jaExistentes?: number
  emFalta?: number
  mensagem?: string | null
  contrato?: string | null
  locaisCriados?: number
  emQuarentena?: number
}

export interface IngestaoResponse {
  eventoId?: string
  eventoNovo?: boolean
  estacaoId?: string
  estacaoNome?: string | null
  data?: string
  milimetros?: number
  fonte?: OrigemDados
  acumuladoMudou?: boolean
  explicacaoSimples?: string | null
  apolicesAvaliadas?: Array<ApoliceAvaliadaResponse> | null
  notificacoesChuvaCriadas?: number
  avisos?: Array<string> | null
  duplicado?: boolean
  atrasoHoras?: number | null
  temperaturaGuardada?: boolean
  emQuarentena?: boolean
}

export interface InicioAgricultorResponse {
  saudacao?: string | null
  fazenda?: RefResponse | null
  campanha?: string | null
  apolice?: ApoliceInicioResponse | null
  proximaAccao?: ProximaAccaoResponse | null
  chuva30Dias?: ChuvaInicioResponse | null
  indemnizacao?: IndemnizacaoInicioResponse | null
  serie?: Array<SerieDiariaPontoResponse> | null
  notificacoesPorLer?: number
  geradoEm?: string
}

export interface InspeccaoLoteResponse {
  lote?: LoteResponse | null
  inspeccao?: RelatorioInspeccao | null
  mapeamentoProposto?: MapeamentoResponse | null
}

export interface InspectorInicioResponse {
  missoesAtribuidas?: number
  atribuidas?: Array<MissaoInspectorResumoResponse> | null
  prioritarias?: Array<MissaoInspectorResumoResponse> | null
  visitasAgendadas?: number
  proximaVisita?: MissaoInspectorResumoResponse | null
  rascunhosPorEnviar?: number
  proximasTarefas?: Array<TarefaInspectorResponse> | null
  geradoEm?: string
}

export interface InspectorOpcaoResponse {
  id?: string
  nomeCompleto?: string | null
}

export interface ItemCatalogoResponse {
  codigo?: string | null
  rotulo?: string | null
  descricao?: string | null
  corToken?: string | null
  ordem?: number
}

export interface ItemFilaResponse {
  referencia?: string | null
  tipo?: string | null
  clienteOuAmbito?: string | null
  assunto?: string | null
  prazo?: string | null
  prioridade?: PrioridadeFila
  prioridadeNome?: string | null
  estado?: string | null
  rota?: RotaRecursoResponse | null
  criadoEm?: string
}

export interface ItemFilaResponsePaginaNumeradaResponse {
  itens?: Array<ItemFilaResponse> | null
  pagina?: number
  tamanho?: number
  total?: number
}

export interface ItemRelatorio {
  codigo?: string | null
  severidade?: Severidade
  contagem?: number
  descricao?: string | null
  exemplos?: Array<string> | null
}

export interface JanelaMonitorizadaResponse {
  apoliceId?: string
  numero?: string | null
  janelaInicio?: string
  janelaFim?: string
  estadoJanela?: string | null
  diasParaFechar?: number
  temEvento?: boolean
}

export interface LacunaDatas {
  local?: string | null
  de?: string
  ate?: string
  dias?: number
}

export interface LacunaResponse {
  inicio?: string
  fim?: string
  dias?: number
  chirpsMm?: number | null
  chirpsDiasComValor?: number
}

export interface LacunasEstacaoResponse {
  localObservacaoId?: string
  codigo?: string | null
  fonteCodigo?: string | null
  inicio?: string
  fim?: string
  diasSemDadosValidos?: number
  lacunas?: Array<LacunaResponse> | null
  celulaChirps?: string | null
  aviso?: string | null
}

export type LayoutTabela = "Longo" | "Largo"

export interface LeituraQuarentenaResponse {
  id?: string
  estacaoId?: string
  estacaoNome?: string | null
  data?: string
  milimetros?: number
  recebidoEm?: string
  estacaoVirtual?: boolean
}

export interface LeituraResponse {
  data?: string
  milimetros?: number
  fonte?: OrigemDados
}

export interface LimiteApolice {
  tipo?: TipoEventoIndice
  grau?: number
  nome?: string | null
  limitePct?: number
  limiteMm?: number
  indemnizacaoPct?: number
  valorAoa?: number
}

export interface LimiteClimaResponse {
  valor?: number
  unidade?: string | null
  direccao?: string | null
  janelaDias?: number
}

export interface LinhaComparacaoResponse {
  localCodigo?: string | null
  inicio?: string
  fim?: string
  milimetrosA?: number | null
  milimetrosB?: number | null
  diferenca?: number | null
}

export interface LinhaImportacaoParametroResponse {
  linha?: number
  codigo?: string | null
  antes?: string | null
  depois?: string | null
  alterada?: boolean
  erros?: Array<string> | null
  ok?: boolean
  valorActual?: number | null
  valorNovo?: number | null
  avisos?: Array<string> | null
}

export interface LinhaTempoResponse {
  quando?: string
  tipo?: string | null
  fonte?: string | null
  descricao?: string | null
}

export interface LocalObservacaoResponse {
  id?: string
  codigo?: string | null
  tipo?: TipoLocalObservacao
  latitude?: number
  longitude?: number
  altitude?: number | null
  regiao?: RegiaoClimatica | null
  provincia?: Provincia | null
  estado?: EstadoLocalObservacao
}

export interface LocalPreviaResponse {
  id?: string | null
  codigo?: string | null
  nome?: string | null
  provincia?: Provincia
  municipio?: string | null
  latitude?: number
  longitude?: number
  criadoAgora?: boolean
  coordenadasAproximadas?: boolean
  origemCoordenadas?: OrigemCoordenadas
  estado?: EstadoLocalObservacao
}

export interface LocalizacaoRequest {
  provincia?: Provincia
  municipio?: string | null
  comuna?: string | null
  referencia?: string | null
  latitude?: number | null
  longitude?: number | null
  precisaoMetros?: number | null
  origem?: OrigemCoordenadas | null
}

export interface LocalizacaoResponse {
  provincia?: Provincia
  municipio?: string | null
  comuna?: string | null
  referencia?: string | null
  latitude?: number | null
  longitude?: number | null
  precisaoMetros?: number | null
  origem?: OrigemCoordenadas | null
  provinciaNome?: string | null
}

export interface LoteResponse {
  id?: string
  fonteDadosId?: string
  fonteCodigo?: string | null
  nomeFicheiro?: string | null
  hashSha256?: string | null
  tamanhoBytes?: number
  recebidoEm?: string
  recebidoPor?: string | null
  mapeamentoId?: string | null
  mapeamentoVersao?: number | null
  estado?: EstadoLote
  armazenamentoRef?: string | null
  observacoesGravadas?: number
  relatorio?: unknown
  novo?: boolean
}

export interface MapaCoberturaResponse {
  type?: string | null
  atribuicao?: string | null
  features?: Array<FeatureCoberturaResponse> | null
}

export interface MapaResponse {
  fonteCodigo?: string | null
  inicio?: string
  fim?: string
  pontos?: Array<PontoMapaResponse> | null
  metodo?: string | null
}

export interface MapeamentoResponse {
  id?: string
  fonteDadosId?: string
  fonteCodigo?: string | null
  versao?: number
  formato?: FormatoMapeamento
  estado?: EstadoMapeamento
  criadoPor?: string | null
  criadoEm?: string
  config?: unknown
}

export interface MargemErroFonteResponse {
  id?: string
  fonteDadosId?: string
  fonteCodigo?: string | null
  referenciaFonteDadosId?: string | null
  referenciaCodigo?: string | null
  regiao?: RegiaoClimatica
  granularidade?: Granularidade
  viesMedioMm?: number | null
  eamMm?: number | null
  rmseMm?: number | null
  correlacao?: number | null
  n?: number
  referencia?: ReferenciaMargem
  periodoReferenciaInicio?: string
  periodoReferenciaFim?: string
  estado?: EstadoMargem
  completudePct?: number
  numeroPentadas?: number
  metodo?: string | null
  calculadoPor?: string | null
  calculadaEm?: string
  natureza?: string | null
}

export interface MargemErroResponse {
  margemMm?: number | null
  limitrofe?: boolean
  distanciaAoLimiteMm?: number | null
  explicacao?: string | null
}

export interface MedidoResponse {
  fonte?: string | null
  versao?: string | null
  data?: string | null
  chuvaMm?: number | null
  normalMm?: number | null
}

export interface MensagemCasoRequest {
  texto?: string | null
  visivelAgricultor?: boolean
}

/** Nenhuma · FactorMultiplicativo = Factor multiplicativo · MapeamentoPorQuantis = Mapeamento por quantis */
export type MetodoCalibracao = "Nenhuma" | "FactorMultiplicativo" | "MapeamentoPorQuantis"

/** MulticaixaExpress = Multicaixa Express · ReferenciaBancaria = Referência bancária */
export type MetodoPagamento = "MulticaixaExpress" | "ReferenciaBancaria"

export interface MinimosCoberturaResponse {
  anosSerieMin?: number
  completudeMinPct?: number
  raioEstacaoKm?: number
  suspeitosMaxPct?: number
  minimoParaVender?: EstadoCobertura
  aceitaSoGrelha?: boolean
}

export interface MissaoInspectorResumoResponse {
  id?: string
  referencia?: string | null
  tipo?: TipoMissao
  estado?: EstadoMissao
  parcelaNome?: string | null
  fazendaNome?: string | null
  provincia?: string | null
  dataLimite?: string
  dataProposta?: string | null
  estadoVisita?: EstadoVisita | null
  prioritaria?: boolean
  objectivo?: string | null
}

export interface MissaoResponse {
  id?: string
  tipo?: TipoMissao
  estado?: EstadoMissao
  parcelaId?: string
  eventoSinistroId?: string | null
  inspectorId?: string
  inspectorNome?: string | null
  criadaPorId?: string | null
  dataLimite?: string
  instrucoes?: string | null
  relatorio?: string | null
  relatorioLatitude?: number | null
  relatorioLongitude?: number | null
  motivoCancelamento?: string | null
  criadoEm?: string
  iniciadaEm?: string | null
  concluidaEm?: string | null
  parcela?: ParcelaMissaoResponse | null
  proximasAccoes?: Array<AccaoDisponivelResponse> | null
  referencia?: string | null
  casoId?: string | null
  propostaId?: string | null
  objectivo?: string | null
  dataProposta?: string | null
  estadoVisita?: EstadoVisita | null
  motivoVisita?: string | null
  preparadaEm?: string | null
  preparacao?: PreparacaoVisitaResponse | null
  impedimento?: ImpedimentoVisitaResponse | null
  checkIn?: CheckInResponse | null
  estadoRelatorio?: EstadoRelatorioMissao | null
  evidencias?: number
  passos?: Array<PassoMissaoResponse> | null
}

export interface MonitorizacaoResponse {
  hoje?: string
  janelas?: Array<JanelaMonitorizadaResponse> | null
  pendentesPorEstado?: {
    Avaliacao?: number
    Confirmado?: number
    EmRevisao?: number
    Aprovado?: number
    Rejeitado?: number
    Pago?: number
    Suspenso?: number
  } | null
  pendentes?: Array<EventoSinistroResponse> | null
}

export interface MotivoRequest {
  motivo?: string | null
}

/** Rodada · Saida = Saída · PalavraPasseAlterada = Palavra-passe alterada · UtilizadorInactivo = Utilizador bloqueado ou desactivado · Reutilizacao = Refresh reutilizado */
export type MotivoRevogacaoSessao = "Rodada" | "Saida" | "PalavraPasseAlterada" | "UtilizadorInactivo" | "Reutilizacao"

export interface MudarEstadoEstacaoRequest {
  estado?: EstadoLocalObservacao
  motivo?: string | null
  fundirComId?: string | null
}

export interface MudarEstadoUtilizadorRequest {
  estado?: EstadoUtilizador
  motivo?: string | null
}

/** Provincia = Província */
export type NivelZona = "Provincia"

export interface NotificacaoEquipaResponse {
  id?: string
  titulo?: string | null
  mensagem?: string | null
  propostaId?: string | null
  lida?: boolean
  criadaEm?: string
  missaoId?: string | null
}

export interface NotificacaoResponse {
  id?: string
  agricultorId?: string
  apoliceId?: string | null
  tipo?: TipoNotificacao
  tipoNome?: string | null
  titulo?: string | null
  mensagem?: string | null
  lida?: boolean
  criadaEm?: string
  preVisualizacao?: string | null
}

export interface NovaVersaoProdutoRequest {
  limiteAutorizacaoAutomatica?: number
  motivo?: string | null
  motivosParametros?: {
    [chave: string]: string
  } | null
}

export interface ObservacaoPrecipitacaoResponse {
  id?: string
  fonteCodigo?: string | null
  fonteNome?: string | null
  versao?: string | null
  estadoVersao?: EstadoVersao
  localCodigo?: string | null
  inicio?: string
  fim?: string
  granularidade?: Granularidade
  milimetros?: number | null
  milimetrosCalibrados?: number | null
  qualidade?: QualidadeObservacao
  ingeridaEm?: string
  hashOrigem?: string | null
  hashBruto?: string | null
  explicacao?: string | null
}

export interface OpcaoResponse {
  codigo?: string | null
  nome?: string | null
}

/** Sistema · Agricultor · Funcionario = Funcionário NOSSA */
export type OrigemCaso = "Sistema" | "Agricultor" | "Funcionario"

/** Gps = GPS · PontoNoMapa = Ponto no mapa · Informada · CentroideProvincia = Centroide da província (aproximada) */
export type OrigemCoordenadas = "Gps" | "PontoNoMapa" | "Informada" | "CentroideProvincia"

/** Inamet = INAMET · Ggpen = GGPEN · Simulada */
export type OrigemDados = "Inamet" | "Ggpen" | "Simulada"

export type OrigemDia = "Principal" | "Preenchido" | "EmFalta" | "Quarentena"

/** NOSSA · INAMET · Backtest · Literatura · EquipaCadeLabs = Equipa CADE Labs */
export type OrigemParametro = "NOSSA" | "INAMET" | "Backtest" | "Literatura" | "EquipaCadeLabs"

export interface PacoteResponse {
  id?: string
  fonteDadosId?: string
  fonteCodigo?: string | null
  mapeamentoId?: string
  nome?: string | null
  hashSha256?: string | null
  recebidoEm?: string
  recebidoPor?: string | null
  estado?: EstadoPacote
  ficheiros?: Array<FicheiroPacoteResponse> | null
  ignorados?: Array<string> | null
  trabalho?: TrabalhoResponse | null
  resumo?: unknown
  novo?: boolean
}

export interface PagamentoAgricultorResponse {
  id?: string
  referencia?: string | null
  eventoId?: string
  eventoReferencia?: string | null
  valor?: number
  moeda?: string | null
  estado?: EstadoPagamentoIndemnizacao
  estadoNome?: string | null
  valorObservado?: number
  limite?: number
  regraAplicada?: string | null
  criadoEm?: string
  enviadoEm?: string | null
  recebidoEm?: string | null
}

export interface PagamentoAgricultorResponsePaginaNumeradaResponse {
  itens?: Array<PagamentoAgricultorResponse> | null
  pagina?: number
  tamanho?: number
  total?: number
}

export interface PagamentoDetalheResponse {
  id?: string
  referencia?: string | null
  agricultor?: RefResponse | null
  provincia?: string | null
  apoliceId?: string
  apoliceReferencia?: string | null
  eventoId?: string
  eventoReferencia?: string | null
  valor?: number
  estado?: EstadoPagamentoIndemnizacao
  estadoNome?: string | null
  calculo?: CalculoPagamentoResponse | null
  etapas?: Array<EtapaResponse> | null
  criadoPor?: string | null
  decididoPor?: string | null
  autorizadoPor?: string | null
  rejeitadoPor?: string | null
  motivoRejeicao?: string | null
  motivoExcepcao?: string | null
  separacaoFuncoesActiva?: boolean
  podeAutorizar?: boolean
  motivoNaoPodeAutorizar?: string | null
  criadoEm?: string
  moeda?: string | null
}

export interface PagamentoListaItemResponse {
  id?: string
  referencia?: string | null
  agricultor?: RefResponse | null
  provincia?: string | null
  apoliceId?: string
  apoliceReferencia?: string | null
  eventoId?: string
  eventoReferencia?: string | null
  valor?: number
  estado?: EstadoPagamentoIndemnizacao
  estadoNome?: string | null
  criadoPor?: string | null
  criadoEm?: string
  moeda?: string | null
  prazo?: string | null
  enviadoEm?: string | null
  recebidoEm?: string | null
  contaDestino?: string | null
}

export interface PagamentoListaItemResponsePaginaNumeradaResponse {
  itens?: Array<PagamentoListaItemResponse> | null
  pagina?: number
  tamanho?: number
  total?: number
}

export interface PagamentoPremioResponse {
  id?: string
  propostaId?: string
  valor?: number
  estado?: EstadoPagamentoPremio
  estadoNome?: string | null
  referencia?: string | null
  simulado?: boolean
  pedidoEm?: string
  confirmadoEm?: string | null
}

export interface PagamentoPropostaResponse {
  propostaId?: string
  propostaReferencia?: string | null
  pagamentoId?: string | null
  valor?: number
  referenciaPagamento?: string | null
  metodosDisponiveis?: Array<MetodoPagamento> | null
  estado?: string | null
  metodo?: MetodoPagamento | null
  pagoEm?: string | null
  simulado?: boolean
  moeda?: string | null
}

export interface PagamentosApoliceResponse {
  premio?: PagamentoPremioResponse | null
  indemnizacoes?: Array<IndemnizacaoListaResponse> | null
}

export interface PainelResumoResponse {
  apolicesPorEstado?: {
    [chave: string]: number
  } | null
  totalApolices?: number
  ultimosEventos?: Array<EventoResponse> | null
  ultimasDecisoes?: Array<DecisaoResumoResponse> | null
  totalCalculado?: number
  totalPagoSimulado?: number
  agricultores?: TotalVariacaoResponse | null
  fazendas?: FazendasPainelResponse | null
  apolicesActivas?: ApolicesActivasPainelResponse | null
  premios?: PremiosPainelResponse | null
  indemnizacoes?: IndemnizacoesPainelResponse | null
  pedidosPendentes?: PedidosPendentesPainelResponse | null
  filtros?: FiltrosPainelResponse | null
  geradoEm?: string | null
}

/** Principal · Confirmacao = Confirmação · Contingencia = Comparação/contingência · Sombra · Desactivada */
export type PapelFonte = "Principal" | "Confirmacao" | "Contingencia" | "Sombra" | "Desactivada"

export interface ParametroActuarialResponse {
  id?: string
  codigo?: string | null
  descricao?: string | null
  valor?: number
  unidade?: string | null
  escopo?: EscopoParametro
  escopoId?: string | null
  estado?: EstadoParametro
  origem?: string | null
  justificacao?: string | null
  versao?: number
  validoDe?: string
  validoAte?: string | null
  aprovadoPor?: string | null
  referenciaDocumento?: string | null
  incerteza?: number | null
  metodo?: string | null
  periodoInicio?: string | null
  periodoFim?: string | null
  origemTipo?: OrigemParametro | null
  incertezaMin?: number | null
  incertezaMax?: number | null
  valorMin?: number | null
  valorMax?: number | null
}

export interface ParametroPendenteResponse {
  codigo?: string | null
  descricao?: string | null
  valor?: number
  unidade?: string | null
  estado?: EstadoParametro
  pergunta?: string | null
}

export interface ParametroUsadoResponse {
  codigo?: string | null
  versao?: number
  estado?: string | null
  valor?: number
  unidade?: string | null
}

export interface ParametroVersaoResponse {
  codigo?: string | null
  versao?: number
  valor?: number
  unidade?: string | null
  estado?: EstadoParametro
  origemTipo?: OrigemParametro | null
  origem?: string | null
  justificacao?: string | null
  metodo?: string | null
  periodoInicio?: string | null
  periodoFim?: string | null
  incertezaMin?: number | null
  incertezaMax?: number | null
  validoDe?: string
  validoAte?: string | null
  aprovadoPor?: string | null
  referenciaDocumento?: string | null
  motivo?: string | null
  criadaPor?: string | null
  criadaEm?: string
}

export interface ParametrosPendentesResumoResponse {
  total?: number
  porEstado?: {
    [chave: string]: number
  } | null
  semJustificacao?: number
  semFonte?: number
}

export interface ParcelaApolice {
  parcelaId?: string
  nome?: string | null
  fazenda?: string | null
  provincia?: Provincia
  latitude?: number
  longitude?: number
  geoJson?: string | null
  areaDeclaradaHa?: number
  areaMedidaHa?: number | null
  areaSeguradaHa?: number
  celulaCodigo?: string | null
}

export interface ParcelaCulturaResponse {
  id?: string
  cultura?: Cultura
  culturaNome?: string | null
  campanha?: string | null
  percentagemArea?: number
  areaHa?: number
  areaOriginal?: AreaResponse | null
  temApolice?: boolean
}

export interface ParcelaMissaoResponse {
  parcelaId?: string
  nomeParcela?: string | null
  nomeFazenda?: string | null
  localizacao?: LocalizacaoResponse | null
  cultura?: Cultura
  areaHectares?: number
}

export interface ParcelaResponse {
  id?: string
  fazendaId?: string
  nome?: string | null
  cultura?: Cultura
  culturaNome?: string | null
  areaHectares?: number
  areaHa?: number
  areaOriginal?: AreaResponse | null
  campanha?: string | null
  culturas?: Array<ParcelaCulturaResponse> | null
  percentagemLivre?: number
  geometriaGeoJson?: string | null
  latitude?: number | null
  longitude?: number | null
  areaMedidaHa?: number | null
  provincia?: Provincia | null
  provinciaNome?: string | null
  municipio?: string | null
  referencia?: ReferenciaParcelaResponse | null
  fonteAgua?: FonteAguaResponse | null
}

export interface PassoAuditoriaResponse {
  em?: string
  actor?: string | null
  perfil?: string | null
  accao?: string | null
  detalhe?: string | null
}

/** DetalheMissao = Detalhe da missão · PreparacaoVisita = Preparação da visita · VisitaCampo = Visita ao campo · Evidencias = Evidências · Relatorio = Relatório · Complementos */
export type PassoMissao = "DetalheMissao" | "PreparacaoVisita" | "VisitaCampo" | "Evidencias" | "Relatorio" | "Complementos"

export interface PassoMissaoResponse {
  passo?: PassoMissao
  nome?: string | null
  estado?: EstadoPasso
  estadoNome?: string | null
}

export interface PedidoDuplicadoResponse {
  id?: string
  eventoId?: string
  eventoReferencia?: string | null
  apoliceId?: string
  apoliceNumero?: string | null
  chave?: string | null
  pedidoPor?: string | null
  recebidoEm?: string
}

export interface PedidoTokenRequest {
  utilizador?: string | null
  perfil?: PerfilUtilizador
  agricultorId?: string | null
  senha?: string | null
}

export interface PedidosPendentesPainelResponse {
  total?: number
  prioritarios?: number
}

export interface PentadaConsensoResponse {
  inicio?: string
  fim?: string
  milimetros?: number | null
  decisora?: ValorFonteConsensoResponse | null
  outras?: Array<ValorFonteConsensoResponse> | null
  explicacao?: string | null
}

/** Sistema · Agricultor · FuncionarioNossa = Funcionário NOSSA · Inspector · Gestor · Operador */
export type PerfilActor = "Sistema" | "Agricultor" | "FuncionarioNossa" | "Inspector" | "Gestor" | "Operador"

export type PerfilUtilizador = "Cliente" | "Gestor" | "Operador" | "Inspector"

export interface PeriodoPreviaResponse {
  inicio?: string
  fim?: string
  dias?: number
}

export interface PeriodoResponse {
  inicio?: string
  fim?: string
  campanha?: string | null
  vendaAte?: string
  nota?: string | null
}

export interface PessoaRefResponse {
  id?: string
  nome?: string | null
}

export interface PontoEvolucaoResponse {
  mes?: string | null
  premiosEmitidos?: number
  premiosRecebidos?: number
}

export interface PontoIndiceResponse {
  data?: string
  mm?: number | null
  indicePct?: number
  confirmacaoPct?: number | null
  origem?: OrigemDia
}

export interface PontoMapaResponse {
  localId?: string
  codigo?: string | null
  tipo?: TipoLocalObservacao
  latitude?: number
  longitude?: number
  provincia?: Provincia | null
  estado?: EstadoLocalObservacao
  milimetros?: number | null
  diasComDado?: number
  diasEsperados?: number
  completudePct?: number
}

export interface PontoNaCamadaResponse {
  camadaId?: string
  latitude?: number
  longitude?: number
  dentro?: boolean
  featureIndice?: number | null
  propriedades?: {
    [chave: string]: string | null
  } | null
  metodo?: string | null
  explicacao?: string | null
}

export interface PontoSerieResponse {
  data?: string
  mm?: number | null
  acumuladoMm?: number
}

export interface PremioResponse {
  puro?: number
  margem?: number
  imposto?: number
  total?: number
  passos?: Array<string> | null
}

export interface PremiosPainelResponse {
  emitido?: number
  recebido?: number
  pctConfirmado?: number
  moeda?: string | null
}

export interface PreparacaoVisitaRequest {
  checklist?: Array<string> | null
  notas?: string | null
}

export interface PreparacaoVisitaResponse {
  checklist?: Array<string> | null
  notas?: string | null
}

export interface PreviaFicheiroDadosResponse {
  loteId?: string
  estadoLote?: EstadoLote
  jaImportado?: boolean
  podeAceitar?: boolean
  expiraEm?: string
  formato?: string | null
  fonteId?: string
  fonteCodigo?: string | null
  ficheiro?: FicheiroPreviaResponse | null
  periodo?: PeriodoPreviaResponse | null
  local?: LocalPreviaResponse | null
  resumo?: ResumoPreviaResponse | null
  avisos?: Array<string> | null
  erros?: Array<string> | null
  coberturaProvincia?: CoberturaProvinciaResponse | null
}

export type PrioridadeCaso = "Baixa" | "Normal" | "Alta"

/** Alta · Media = Média · Normal */
export type PrioridadeFila = "Alta" | "Media" | "Normal"

export interface ProdutoRefResponse {
  id?: string
  nome?: string | null
  versao?: number
}

export interface ProdutoResponse {
  id?: string
  produtoRaizId?: string
  versao?: number
  activo?: boolean
  nome?: string | null
  cultura?: Cultura
  culturaNome?: string | null
  risco?: RiscoCoberto
  limiteAutorizacaoAutomatica?: number
  motivoAlteracao?: string | null
  criadoPor?: string | null
  criadoEm?: string
  apolicesEmVigor?: number
  regiaoCodigo?: string | null
  regiaoNome?: string | null
  demo?: boolean
  avisos?: Array<string> | null
}

export interface ProdutoResumoResponse {
  id?: string
  nome?: string | null
  versao?: number
}

export interface ProporParametrosRequest {
  motivo?: string | null
}

export interface ProporVisitaRequest {
  data?: string | null
  motivo?: string | null
}

export interface PropostaListaItemResponse {
  id?: string
  referencia?: string | null
  agricultor?: RefResponse | null
  fazenda?: RefResponse | null
  parcela?: RefResponse | null
  provincia?: string | null
  produto?: ProdutoRefResponse | null
  capital?: number
  premio?: number
  vigencia?: VigenciaResponse | null
  estado?: EstadoProposta
  estadoNome?: string | null
  etapas?: Array<EtapaResponse> | null
  criadaEm?: string
  moeda?: string | null
  estadoVistoria?: EstadoVistoria | null
  estadoVistoriaNome?: string | null
}

export interface PropostaListaItemResponsePaginaNumeradaResponse {
  itens?: Array<PropostaListaItemResponse> | null
  pagina?: number
  tamanho?: number
  total?: number
}

export interface PropostaResponse {
  id?: string
  estado?: EstadoProposta
  estadoNome?: string | null
  parcelaId?: string
  cultura?: Cultura
  campanha?: string | null
  produtoId?: string
  produtoVersao?: number
  dataSementeira?: string
  capital?: number
  premioPuro?: number
  margem?: number
  imposto?: number
  premioTotal?: number
  premioPassos?: Array<string> | null
  cotadaEm?: string
  expiraEm?: string
  condicoesAceitesEm?: string | null
  pagamento?: PagamentoPremioResponse | null
  apoliceId?: string | null
  motivoRecusa?: string | null
  condicoes?: string | null
  referencia?: string | null
  vistoria?: VistoriaPropostaResponse | null
  condicoesApolice?: CondicoesApolice | null
  avisos?: Array<string> | null
  proximasAccoes?: Array<AccaoDisponivelResponse> | null
}

/** Bengo · Benguela · Bie = Bié · Cabinda · Cuando · CuanzaNorte = Cuanza Norte · CuanzaSul = Cuanza Sul · Cubango · Cunene · Huambo · Huila = Huíla · IcoloEBengo = Icolo e Bengo · Luanda · LundaNorte = Lunda Norte · LundaSul = Lunda Sul · Malanje · Moxico · MoxicoLeste = Moxico Leste · Namibe · Uige = Uíge · Zaire */
export type Provincia = "Bengo" | "Benguela" | "Bie" | "Cabinda" | "Cuando" | "CuanzaNorte" | "CuanzaSul" | "Cubango" | "Cunene" | "Huambo" | "Huila" | "IcoloEBengo" | "Luanda" | "LundaNorte" | "LundaSul" | "Malanje" | "Moxico" | "MoxicoLeste" | "Namibe" | "Uige" | "Zaire"

export interface ProvinciaCoberturaResponse {
  codigo?: string | null
  nome?: string | null
  estado?: EstadoCobertura
  estadoDescricao?: string | null
  corToken?: string | null
  vendavel?: boolean
  alertas?: Array<string> | null
}

export interface ProvinciaIndicadoresResponse {
  provincia?: string | null
  provinciaNome?: string | null
  agricultores?: number
  apolices?: number
  capital?: number
  indemnizacoes?: number
}

export interface ProximaAccaoResponse {
  tipo?: string | null
  titulo?: string | null
  descricao?: string | null
  accao?: string | null
}

export interface QualidadeEstacaoResponse {
  id?: string
  de?: string
  ate?: string
  diasJanela?: number
  diasComValor?: number
  completudePct?: number
  porQualidade?: {
    Actualizado?: number
    Preliminar?: number
    Atrasado?: number
    EmFalta?: number
    Divergente?: number
    Suspeito?: number
  } | null
  suspeitos?: number
  primeira?: string | null
  ultima?: string | null
  nota?: string | null
  porEstadoQualidade?: {
    Valida?: number
    Suspeita?: number
    Rejeitada?: number
  } | null
  virtual?: boolean
  saude?: Array<SaudeLocalResponse> | null
}

export interface QualidadeIndice {
  dias?: number
  emFalta?: number
  faltasPct?: number
  maiorFalhaDias?: number
  preenchidosPct?: number
  semValor?: number
  emQuarentena?: number
  problemas?: Array<string> | null
}

/** Actualizado · Preliminar · Atrasado · EmFalta = Em falta · Divergente · Suspeito */
export type QualidadeObservacao = "Actualizado" | "Preliminar" | "Atrasado" | "EmFalta" | "Divergente" | "Suspeito"

export interface QualidadeProvinciaResponse {
  codigo?: string | null
  nome?: string | null
  pct?: number | null
  limiarMinimoPct?: number
  abaixoDoLimiar?: boolean
}

export interface QualidadeResumoResponse {
  observacoesPorEstado?: {
    [chave: string]: number
  } | null
  conflitosPendentes?: number
  fontes?: Array<SaudeFonteResponse> | null
  estacoesCriticas?: number
  estacoesDegradadas?: number
  estacoesComProblemas?: Array<SaudeLocalResponse> | null
  alertas?: Array<string> | null
  janelaDias?: number
  calculadoEm?: string
}

export interface RecalculoEventoResponse {
  eventoId?: string
  valorGuardado?: number
  valorRecalculado?: number
  igual?: boolean
  estadoRecalculado?: EstadoEventoSinistro
  passos?: Array<string> | null
  indicePct?: number | null
  hashGravado?: string | null
  hashRecalculado?: string | null
}

export interface RecepcaoGgpenResponse {
  recebidos?: number
  novos?: number
  jaExistentes?: number
  erros?: Array<string> | null
}

export interface RecursoEmFaltaResponse {
  codigo?: string | null
  descricao?: string | null
  metodo?: string | null
  endpoint?: string | null
  desbloqueia?: EstadoCobertura
}

export interface RecusarPropostaRequest {
  motivo?: string | null
}

export interface RefResponse {
  id?: string
  nome?: string | null
}

export interface ReferenciaClima {
  tipo?: TipoFonteChuva
  codigo?: string | null
  nome?: string | null
  localId?: string | null
  provincia?: Provincia
  latitude?: number
  longitude?: number
  distanciaKm?: number
  altitude?: number | null
  virtual?: boolean
  motivo?: string | null
  ehEstacao?: boolean
}

export interface ReferenciaIndicadoresResponse {
  data?: string
  provincia?: string | null
  provinciaNome?: string | null
  janelaClimaDe?: string
  janelaClimaAte?: string
  nota?: string | null
}

/** EstacaoINAMET = Estação INAMET · EntreFontes = Entre fontes */
export type ReferenciaMargem = "EstacaoINAMET" | "EntreFontes"

export interface ReferenciaParcelaResponse {
  codigo?: string | null
  nome?: string | null
  estacao?: boolean
  virtual?: boolean
  distanciaKm?: number
  motivo?: string | null
}

export interface ReferenciaResolvidaResponse {
  referencia?: string | null
  tipo?: string | null
  id?: string
  rota?: RotaRecursoResponse | null
}

export interface ReferenciaResponse {
  codigo?: string | null
  nome?: string | null
  tipo?: TipoFonteChuva
  latitude?: number
  longitude?: number
  distanciaKm?: number
  virtual?: boolean
  motivo?: string | null
  sugestao?: string | null
  fontePrincipal?: string | null
  confirmacao?: string | null
  estadoConfirmacao?: EstadoConfirmacao
  comparacaoHistorica?: string | null
}

export interface ReferenciaZonaResponse {
  codigo?: string | null
  nome?: string | null
  tipo?: TipoFonteChuva
  virtual?: boolean
  distanciaKm?: number
  motivo?: string | null
}

/** Noroeste = R1 · Noroeste · Nordeste = R2 · Nordeste · CentroOeste = R3 · Centro-Oeste · CentroLeste = R4 · Centro-Leste · Sudoeste = R5 · Sudoeste · CentroSul = R6 · Centro-Sul · Sudeste = R7 · Sudeste */
export type RegiaoClimatica = "Noroeste" | "Nordeste" | "CentroOeste" | "CentroLeste" | "Sudoeste" | "CentroSul" | "Sudeste"

export interface RegistarClienteRequest {
  email?: string | null
  nomeCompleto?: string | null
  palavraPasse?: string | null
  nif?: string | null
  telefone?: string | null
}

export interface RegistoAuditoriaResponse {
  id?: string
  em?: string
  perfil?: string | null
  actor?: string | null
  accao?: string | null
  entidade?: string | null
  entidadeId?: string | null
  detalhe?: string | null
}

export type RegraAcumulacao = "Soma" | "Nenhuma"

export interface RejeitarPagamentoRequest {
  motivo?: string | null
}

export interface RelatorioInspeccao {
  formato?: FormatoMapeamento
  codificacao?: string | null
  separador?: string | null
  linhasSaltar?: number
  cabecalho?: Array<string> | null
  layout?: LayoutTabela
  colunasProvaveis?: ColunasMapeamento | null
  formatoData?: string | null
  dataAmbigua?: boolean
  primeiraData?: string | null
  ultimaData?: string | null
  linhas?: number
  numeroLocais?: number
  locais?: Array<string> | null
  locaisDesconhecidos?: Array<string> | null
  unidadeProvavel?: UnidadeValor
  razaoUnidade?: string | null
  codigosFaltaSuspeitos?: Array<CodigoFaltaSuspeito> | null
  duplicados?: number
  diasEmLacuna?: number
  saltos?: Array<LacunaDatas> | null
  valoresNegativos?: number
  valoresAcimaDoTeto?: number
  ocorrencias?: Array<ItemRelatorio> | null
  porConfirmar?: Array<string> | null
  mapeamentoProposto?: ConfigMapeamento | null
}

export interface RelatorioMissaoRequest {
  relatorio?: string | null
  latitude?: number | null
  longitude?: number | null
}

export interface RelatorioMissaoV2Request {
  faseCultura?: string | null
  extensaoDanosPct?: number | null
  causaProvavel?: string | null
  observacoes?: string | null
  recomendacao?: string | null
  dadosConfirmados?: boolean | null
}

export interface RelatorioMissaoV2Response {
  missaoId?: string
  missaoReferencia?: string | null
  estado?: EstadoRelatorioMissao | null
  estadoNome?: string | null
  rascunho?: RelatorioVersaoResponse | null
  versoes?: Array<RelatorioVersaoResponse> | null
  complementos?: Array<ComplementoMissaoResponse> | null
  aprovadoEm?: string | null
  aprovadoPor?: string | null
}

export interface RelatorioRecebidoResponse {
  missaoId?: string
  referencia?: string | null
  versao?: number
  enviadoEm?: string | null
}

export interface RelatorioValidacaoLote {
  mapeamentoId?: string
  mapeamentoVersao?: number
  formato?: FormatoMapeamento
  versaoConjunto?: string | null
  linhas?: number
  observacoes?: number
  comValor?: number
  emFalta?: number
  locais?: number
  de?: string | null
  ate?: string | null
  completude?: Array<CompletudeLocal> | null
  verificacoes?: Array<ItemRelatorio> | null
  erros?: number
  avisos?: number
  podeAceitar?: boolean
  aGravar?: number | null
  jaExistentes?: number | null
  locaisNovos?: number | null
  resumo?: string | null
}

export interface RelatorioVersaoResponse {
  id?: string
  versao?: number
  faseCultura?: string | null
  extensaoDanosPct?: number | null
  causaProvavel?: string | null
  observacoes?: string | null
  recomendacao?: string | null
  enviadoEm?: string | null
  enviadoPor?: string | null
  complementoId?: string | null
  alteradoEm?: string
  dadosConfirmados?: boolean | null
}

export interface RenovarRequest {
  refreshToken?: string | null
}

export interface ResolverConflitoRequest {
  escolha?: string | null
  motivo?: string | null
}

export interface ResponderVisitaRequest {
  aceitar?: boolean | null
  novaData?: string | null
  motivo?: string | null
}

export interface ResultadoCadeiaResponse {
  valor?: number
  unidade?: string | null
  descricao?: string | null
}

export interface ResumoComparacaoResponse {
  pentadas?: number
  pentadasComparadas?: number
  pentadasEmFalta?: number
  viesMedio?: number | null
  correlacao?: number | null
  eamMm?: number | null
  rmseMm?: number | null
  completudePct?: number
}

export interface ResumoPreviaResponse {
  linhas?: number
  validas?: number
  suspeitas?: number
  rejeitadas?: number
  emFalta?: number
  duplicadasIgnoradas?: number
  conflitosEmQuarentena?: number
  lacunas?: number
}

export interface RevisaoRelatorioRequest {
  decisao?: string | null
  texto?: string | null
}

export interface RiscoBaseResponse {
  eventoId?: string
  eventoReferencia?: string | null
  apoliceId?: string
  apoliceNumero?: string | null
  campanha?: string | null
  indicePct?: number | null
  nivelNome?: string | null
  alerta?: string | null
  criadoEm?: string
}

/** Seca · ExcessoChuva = Excesso de chuva · SecaEExcesso = Seca e excesso de chuva */
export type RiscoCoberto = "Seca" | "ExcessoChuva" | "SecaEExcesso"

export interface RiscoLocalizacaoResponse {
  codigo?: string | null
  nome?: string | null
  tipo?: TipoFonteChuva
  provincia?: Provincia
  provinciaNome?: string | null
  latitude?: number
  longitude?: number
  virtual?: boolean
  estado?: EstadoLocalizacao
  estadoNome?: string | null
  perdaEsperada?: number | null
  desvioPadrao?: number | null
  frequencia?: number | null
  anos?: number
  piorAno?: number | null
  normalMm?: number | null
  taxaComercialPct?: number | null
  lambda?: number
  confirmacao?: EstadoConfirmacao
  confirmacaoTexto?: string | null
  nota?: string | null
}

export interface RiscoLocalizacoesResponse {
  cultura?: Cultura
  taxaMaximaPct?: number
  localizacoes?: Array<RiscoLocalizacaoResponse> | null
}

export interface RiscoResponse {
  perdaEsperada?: number
  desvioPadrao?: number
  frequencia?: number
  anosComPagamento?: number
  anosTotal?: number
  piorAno?: number
  piorAnoMm?: number
  piorAnoTaxa?: number
  frase?: string | null
  lambda?: number
  lambdaMotivo?: string | null
  serieCompletada?: boolean
  estado?: EstadoLocalizacao
  estadoNome?: string | null
  percentisMm?: {
    [chave: string]: number
  } | null
  anos?: Array<AnoRisco> | null
  anosExcluidos?: Array<number> | null
}

export interface RotaRecursoResponse {
  recurso?: string | null
  id?: string | null
  caminho?: string | null
}

export interface SairRequest {
  refreshToken?: string | null
}

/** Saudavel = Saudável · Degradada · Critica = Crítica · SemDados = Sem dados */
export type SaudeDados = "Saudavel" | "Degradada" | "Critica" | "SemDados"

export interface SaudeFonteResponse {
  fonteDadosId?: string
  codigo?: string | null
  nome?: string | null
  papel?: PapelFonte
  activa?: boolean
  estado?: SaudeDados
  estadoNome?: string | null
  completudePct?: number
  diasSemDados?: number | null
  ultimaIngestao?: string | null
  locais?: number
  motivos?: Array<string> | null
}

export interface SaudeLocalResponse {
  localObservacaoId?: string
  codigo?: string | null
  fonteCodigo?: string | null
  virtual?: boolean
  estado?: SaudeDados
  estadoNome?: string | null
  completudePct?: number
  diasSemDados?: number | null
  suspeitas?: number
  rejeitadas?: number
  motivos?: Array<string> | null
}

export interface SensibilidadeResponse {
  cenario?: string | null
  chuvaMm?: number
  nivel?: number | null
  valor?: number
  estado?: string | null
}

export interface SerieDiariaPontoResponse {
  data?: string
  mm?: number | null
}

export interface SessaoResponse {
  accessToken?: string | null
  tipo?: string | null
  expiraEm?: string
  perfil?: PerfilUtilizador
  refreshToken?: string | null
  refreshExpiraEm?: string
}

export type Severidade = "Erro" | "Aviso"

export interface SimularPagamentoRequest {
  metodo?: MetodoPagamento | null
}

export interface SinalGgpn {
  estado?: EstadoSinalGgpn
  texto?: string | null
  spi3?: number | null
  pctNormal?: number | null
  ndvi?: number | null
  mes?: string | null
  estadoNome?: string | null
}

export interface SincronizacaoEstadoResponse {
  agoraServidor?: string
  missoesActivas?: number
  rascunhosPorEnviar?: number
  operacoesRegistadas?: number
  operacoesConcluidas?: number
  ultimaOperacao?: string | null
  idempotenciaDias?: number
  anexoMaxBytes?: number
  anexosMaxPorRecurso?: number
  tiposAnexoAceites?: Array<string> | null
  recentes?: Array<RelatorioRecebidoResponse> | null
}

export interface SinistrosIndicadoresResponse {
  apolicesAvaliadas?: number
  apolicesComIndemnizacao?: number
  taxaIndemnizacao?: number | null
  indemnizacoesCalculadas?: number
  autorizadas?: number
  pagasSimuladas?: number
  aguardaAutorizacao?: number
  suspensas?: number
  sinistralidade?: number | null
}

export interface SuspenderIndemnizacaoRequest {
  motivo?: string | null
}

export interface TarefaInspectorResponse {
  missaoId?: string
  referencia?: string | null
  tarefa?: string | null
  prazo?: string | null
  fazendaNome?: string | null
  dataVisita?: string | null
}

export interface TemperaturaResponse {
  data?: string
  minimaC?: number | null
  maximaC?: number | null
  recebidaEm?: string
}

export interface TerrenoParcela {
  classeSolo?: string | null
  pctApta?: number
  ndvi?: number | null
  ndviAno?: number | null
}

/** DadosInsuficientes = Dados insuficientes · IndemnizacaoAcimaDoLimite = Indemnização acima do limite · Reclamacao = Reclamação · Outro */
export type TipoCaso = "DadosInsuficientes" | "IndemnizacaoAcimaDoLimite" | "Reclamacao" | "Outro"

/** Iban = IBAN · MulticaixaExpress = Multicaixa Express */
export type TipoContaPagamento = "Iban" | "MulticaixaExpress"

/** AutorizarPagamento = Autorizar pagamento · SuspenderPagamento = Suspender pagamento · RetomarPagamento = Retomar pagamento · ReprocessarAvaliacao = Reprocessar avaliação · PedirInformacao = Pedir informação ao agricultor · Encerrar = Encerrar caso */
export type TipoDecisaoCaso = "AutorizarPagamento" | "SuspenderPagamento" | "RetomarPagamento" | "ReprocessarAvaliacao" | "PedirInformacao" | "Encerrar"

/** Produto · Simulacao = Simulação · Apolice = Apólice · Evento */
export type TipoEntidadeParametro = "Produto" | "Simulacao" | "Apolice" | "Evento"

/** ChuvaDiaria = Chuva diária · AlertaSeca = Alerta de seca */
export type TipoEvento = "ChuvaDiaria" | "AlertaSeca"

/** Criacao = Criação · Mensagem · Decisao = Decisão · Sistema */
export type TipoEventoCaso = "Criacao" | "Mensagem" | "Decisao" | "Sistema"

export type TipoEventoIndice = "Seca" | "Excesso"

/** EntradaComSucesso = Entrada com sucesso · EntradaFalhada = Entrada falhada · BloqueioTemporario = Bloqueio temporário · RefreshReutilizado = Refresh reutilizado · ContaCriada = Conta criada · EstadoContaAlterado = Estado da conta alterado · PalavraPasseAlterada = Palavra-passe alterada · Saida = Saída · ChaveAssinaturaRodada = Chave de assinatura rodada */
export type TipoEventoSeguranca = "EntradaComSucesso" | "EntradaFalhada" | "BloqueioTemporario" | "RefreshReutilizado" | "ContaCriada" | "EstadoContaAlterado" | "PalavraPasseAlterada" | "Saida" | "ChaveAssinaturaRodada"

/** SoChuva = Só chuva · Rio · Lago = Lago ou lagoa · Poco = Poço ou cacimba · Furo · Charca */
export type TipoFonteAgua = "SoChuva" | "Rio" | "Lago" | "Poco" | "Furo" | "Charca"

/** Estacao = Estação meteorológica · ChirpsGrade = Grelha de satélite CHIRPS */
export type TipoFonteChuva = "Estacao" | "ChirpsGrade"

/** Estacao = Estação meteorológica · Grelha = Grelha de satélite · Reanalise = Reanálise */
export type TipoFonteDados = "Estacao" | "Grelha" | "Reanalise"

/** Ausencia = Agricultor ausente · Acesso = Sem acesso ao local · Seguranca = Condições de segurança · Outro = Outro motivo */
export type TipoImpedimento = "Ausencia" | "Acesso" | "Seguranca" | "Outro"

/** Estacao = Estação · Celula = Célula de grelha */
export type TipoLocalObservacao = "Estacao" | "Celula"

/** VistoriaDeParcela = Vistoria de parcela · VerificacaoDeEvento = Verificação de evento · Outro */
export type TipoMissao = "VistoriaDeParcela" | "VerificacaoDeEvento" | "Outro"

/** ApoliceActiva = Apólice activa · ApoliceRecusada = Apólice recusada · AlertaChuva = Alerta de chuva · Indemnizacao = Indemnização · SemIndemnizacao = Sem indemnização · AlertaSeca = Alerta de seca · Caso = Processo · Visita = Visita ao campo */
export type TipoNotificacao = "ApoliceActiva" | "ApoliceRecusada" | "AlertaChuva" | "Indemnizacao" | "SemIndemnizacao" | "AlertaSeca" | "Caso" | "Visita"

/** ImportarObservacoes = Importar observações · RecalcularPentadas = Recalcular pêntadas · RecalcularClimatologia = Recalcular climatologia · ValidarPacote = Validar pacote · AceitarPacote = Aceitar pacote · AvaliarQualidade = Avaliar qualidade · Backtest · Calibracao = Calibração */
export type TipoTrabalho = "ImportarObservacoes" | "RecalcularPentadas" | "RecalcularClimatologia" | "ValidarPacote" | "AceitarPacote" | "AvaliarQualidade" | "Backtest" | "Calibracao"

export interface TokenResponse {
  token?: string | null
  tipo?: string | null
  expiraEm?: string
  perfil?: PerfilUtilizador
}

export interface TotalVariacaoResponse {
  total?: number
  variacaoPct?: number | null
}

export interface TrabalhoResponse {
  id?: string
  tipo?: TipoTrabalho
  estado?: EstadoTrabalho
  progresso?: number
  mensagens?: Array<string> | null
  criadoPor?: string | null
  criadoEm?: string
  iniciadoEm?: string | null
  terminadoEm?: string | null
  tentativas?: number
  proximaTentativa?: string | null
  resultado?: unknown
  retryAfterSegundos?: number | null
  chaveIdempotencia?: string | null
}

export interface TrabalhoResponsePaginaNumeradaResponse {
  itens?: Array<TrabalhoResponse> | null
  pagina?: number
  tamanho?: number
  total?: number
}

export interface TrabalhoResponsePaginaResponse {
  itens?: Array<TrabalhoResponse> | null
  cursor?: string | null
}

export interface TriagemCasoRequest {
  classificacao?: string | null
  prioridade?: PrioridadeCaso | null
  nota?: string | null
}

/** Ha = ha · M2 = m² · Km2 = km² */
export type UnidadeArea = "Ha" | "M2" | "Km2"

export type UnidadeValor = "Mm" | "MmDia" | "Polegadas" | "AcumuladoDesde00h"

export interface UpdateCasoRequest {
  assunto?: string | null
  descricao?: string | null
  assuntoCodigo?: AssuntoCaso | null
  apoliceId?: string | null
}

export interface UpdateFazendaRequest {
  nome?: string | null
  areaHectares?: number | null
  area?: AreaRequest | null
}

export interface UpdateParcelaRequest {
  nome?: string | null
  areaHectares?: number | null
  area?: AreaRequest | null
  geometria?: unknown
  municipio?: string | null
  fonteAgua?: FonteAguaRequest | null
}

/** Livre = Livre (pode exportar-se) · Restrito = Restrito (não sai em exportações) */
export type UsoPermitido = "Livre" | "Restrito"

export interface UtilizadorResponse {
  id?: string
  email?: string | null
  nomeCompleto?: string | null
  perfil?: PerfilUtilizador
  agricultorId?: string | null
  estado?: EstadoUtilizador
  criadoEm?: string
  ultimoLoginEm?: string | null
}

export interface UtilizadorResponsePaginaNumeradaResponse {
  itens?: Array<UtilizadorResponse> | null
  pagina?: number
  tamanho?: number
  total?: number
}

export interface ValidacaoLoteResponse {
  lote?: LoteResponse | null
  relatorio?: RelatorioValidacaoLote | null
}

export interface ValorFonteConsensoResponse {
  fonteCodigo?: string | null
  papel?: PapelFonte
  milimetros?: number | null
  calibrado?: boolean
  diferenca?: number | null
}

export interface ValorSerieNossaResponse {
  fonteDadosId?: string
  inicio?: string
  fim?: string
  granularidade?: Granularidade
  milimetros?: number | null
  qualidade?: QualidadeObservacao
}

export interface VersoesApolice {
  produtoId?: string
  produtoVersao?: number
  parametros?: string | null
  dados?: string | null
}

export interface VigenciaResponse {
  inicio?: string
  fim?: string
}

export interface VisitaAgricultorResponse {
  missaoId?: string
  referencia?: string | null
  tipo?: TipoMissao
  tipoNome?: string | null
  estado?: EstadoMissao
  estadoNome?: string | null
  fazendaNome?: string | null
  parcelaNome?: string | null
  dataProposta?: string | null
  estadoVisita?: EstadoVisita | null
  estadoVisitaNome?: string | null
  motivoVisita?: string | null
  dataLimite?: string
  podeResponder?: boolean
  responderHref?: string | null
}

export interface VisitaAgricultorResponsePaginaNumeradaResponse {
  itens?: Array<VisitaAgricultorResponse> | null
  pagina?: number
  tamanho?: number
  total?: number
}

export interface VistoriaPropostaResponse {
  estado?: EstadoVistoria
  estadoNome?: string | null
  missaoId?: string | null
  missaoReferencia?: string | null
  inspectorNome?: string | null
  dataLimite?: string | null
  dataVisita?: string | null
  estadoVisita?: EstadoVisita | null
  visitadaEm?: string | null
  podeResponder?: boolean
}

export interface ZonaCoberturaResponse {
  codigo?: string | null
  nome?: string | null
  nivel?: NivelZona
  estado?: EstadoCobertura
  estadoDescricao?: string | null
  corToken?: string | null
  vendavel?: boolean
  porque?: Array<string> | null
  oQueFaltaParaSubir?: Array<string> | null
  alertas?: Array<string> | null
  avisos?: Array<string> | null
  estacoes?: Array<EstacaoZonaResponse> | null
  celulasGrelha?: number
  centroideLatitude?: number
  centroideLongitude?: number
  centroideOrigem?: string | null
  temPoligono?: boolean
  limiteAnterior2024?: boolean
  fonteLimites?: string | null
  licenca?: string | null
  minimos?: MinimosCoberturaResponse | null
  recursosEmFalta?: Array<RecursoEmFaltaResponse> | null
}

export interface ZonaParcelaResponse {
  parcelaId?: string
  parcelaNome?: string | null
  fazendaId?: string
  fazendaNome?: string | null
  provinciaCodigo?: string | null
  provinciaNome?: string | null
  municipio?: string | null
  temCoordenadas?: boolean
  estadoCobertura?: EstadoCobertura
  estadoCoberturaNome?: string | null
  podeContratar?: boolean
  codigo?: string | null
  mensagem?: string | null
  oQueFalta?: Array<string> | null
  distanciaEstacaoKm?: number | null
  fontePrincipal?: FonteClimaResponse | null
  avisos?: Array<string> | null
  referencia?: ReferenciaZonaResponse | null
}

/** Todos os caminhos publicados pela API. O cliente só chama estes (ver api/caminhos.ts). */
export const CAMINHOS_API = [
  "/api/v1/agricultores",
  "/api/v1/agricultores/{id}",
  "/api/v1/agricultores/{id}/conta-pagamento",
  "/api/v1/apolices",
  "/api/v1/apolices/{id}",
  "/api/v1/apolices/{id}/clima",
  "/api/v1/apolices/{id}/endossos",
  "/api/v1/apolices/{id}/eventos",
  "/api/v1/apolices/{id}/explicacao",
  "/api/v1/apolices/{id}/indemnizacao/pagamento-simulado",
  "/api/v1/apolices/{id}/indice",
  "/api/v1/apolices/{id}/pagamentos",
  "/api/v1/assuntocaso",
  "/api/v1/atribuicoes",
  "/api/v1/atribuicoes/{id}/papel",
  "/api/v1/auditoria",
  "/api/v1/auditoria/seguranca",
  "/api/v1/auth/alterar-palavra-passe",
  "/api/v1/auth/chaves/rodar",
  "/api/v1/auth/entrar",
  "/api/v1/auth/eu",
  "/api/v1/auth/registar",
  "/api/v1/auth/renovar",
  "/api/v1/auth/sair",
  "/api/v1/auth/token",
  "/api/v1/backtest",
  "/api/v1/backtest/{id}",
  "/api/v1/calibracao",
  "/api/v1/calibracao/executar",
  "/api/v1/calibracao/{id}",
  "/api/v1/calibracao/{id}/propor-parametros",
  "/api/v1/camadas",
  "/api/v1/camadas/{id}/contem",
  "/api/v1/casos",
  "/api/v1/casos/{id}",
  "/api/v1/casos/{id}/anexos",
  "/api/v1/casos/{id}/anexos/{anexoId}",
  "/api/v1/casos/{id}/anexos/{anexoId}/conteudo",
  "/api/v1/casos/{id}/atribuir-missao",
  "/api/v1/casos/{id}/decisao",
  "/api/v1/casos/{id}/mensagens",
  "/api/v1/casos/{id}/submeter",
  "/api/v1/casos/{id}/triagem",
  "/api/v1/catalogos",
  "/api/v1/catalogos/culturas",
  "/api/v1/catalogos/culturas-por-provincia",
  "/api/v1/catalogos/limites-piloto",
  "/api/v1/catalogos/municipios",
  "/api/v1/catalogos/provincias",
  "/api/v1/catalogos/regioes",
  "/api/v1/catalogos/unidades-area",
  "/api/v1/cobertura/mapa",
  "/api/v1/cobertura/resumo",
  "/api/v1/cobertura/zonas/{codigo}",
  "/api/v1/cobrancas",
  "/api/v1/consenso",
  "/api/v1/contratos/{nome}",
  "/api/v1/cotacoes",
  "/api/v1/cultura",
  "/api/v1/culturas",
  "/api/v1/dados/estado",
  "/api/v1/demo",
  "/api/v1/demo/carteira",
  "/api/v1/demo/fluxo/{cenario}",
  "/api/v1/demo/sessao",
  "/api/v1/demo/sessao/apolices/{id}/avancar",
  "/api/v1/demo/sessao/apolices/{id}/chuva/{cenario}",
  "/api/v1/demo/sessao/apolices/{id}/falha",
  "/api/v1/demo/sessao/apolices/{id}/reenviar",
  "/api/v1/demo/sessao/parcelas/{parcelaId}/apolice",
  "/api/v1/donoanexo",
  "/api/v1/ecras/apolice/{id}",
  "/api/v1/ecras/inicio-agricultor",
  "/api/v1/ecras/inspector-inicio",
  "/api/v1/ecras/painel-gestor",
  "/api/v1/escopoparametro",
  "/api/v1/estacoes",
  "/api/v1/estacoes/importar",
  "/api/v1/estacoes/nossa",
  "/api/v1/estacoes/{id}/estado",
  "/api/v1/estacoes/{id}/lacunas",
  "/api/v1/estacoes/{id}/observacoes",
  "/api/v1/estacoes/{id}/qualidade",
  "/api/v1/estacoes/{id}/serie",
  "/api/v1/estadoapolice",
  "/api/v1/estadocalibracao",
  "/api/v1/estadocaso",
  "/api/v1/estadocobertura",
  "/api/v1/estadocoberturaapolice",
  "/api/v1/estadocobranca",
  "/api/v1/estadoconflitoobservacao",
  "/api/v1/estadoconsensojanela",
  "/api/v1/estadoeventosinistro",
  "/api/v1/estadofonte",
  "/api/v1/estadoindemnizacao",
  "/api/v1/estadolocalizacao",
  "/api/v1/estadolocalobservacao",
  "/api/v1/estadolote",
  "/api/v1/estadomapeamento",
  "/api/v1/estadomargem",
  "/api/v1/estadomissao",
  "/api/v1/estadopacote",
  "/api/v1/estadopagamentoindemnizacao",
  "/api/v1/estadopagamentopremio",
  "/api/v1/estadoparametro",
  "/api/v1/estadopasso",
  "/api/v1/estadoproposta",
  "/api/v1/estadoqualidadeobservacao",
  "/api/v1/estadorelatoriomissao",
  "/api/v1/estadotrabalho",
  "/api/v1/estadoutilizador",
  "/api/v1/estadoversao",
  "/api/v1/estadovisita",
  "/api/v1/estadovistoria",
  "/api/v1/eventos",
  "/api/v1/eventos/duplicados",
  "/api/v1/eventos/gerar",
  "/api/v1/eventos/gerar-automatico",
  "/api/v1/eventos/ggpen/alerta",
  "/api/v1/eventos/inamet/chuva",
  "/api/v1/eventos/inamet/quarentena",
  "/api/v1/eventos/inamet/quarentena/{id}/decisao",
  "/api/v1/eventos/inamet/temperaturas/{estacaoId}",
  "/api/v1/eventos/monitorizacao",
  "/api/v1/eventos/risco-base",
  "/api/v1/eventos/sinistros",
  "/api/v1/eventos/{id}",
  "/api/v1/eventos/{id}/decisao",
  "/api/v1/eventos/{id}/evidencia",
  "/api/v1/eventos/{id}/pagamento-simulado",
  "/api/v1/eventos/{id}/pagamento-simulado/confirmar",
  "/api/v1/eventos/{id}/recalculo",
  "/api/v1/eventos/{id}/reproduzir",
  "/api/v1/explicacao",
  "/api/v1/fazendas",
  "/api/v1/fazendas/{id}",
  "/api/v1/ficheiros-dados",
  "/api/v1/ficheiros/{hash}/uso",
  "/api/v1/fila-trabalho",
  "/api/v1/fila-trabalho/contagem",
  "/api/v1/fontes",
  "/api/v1/fontes/chirps/importar",
  "/api/v1/fontes/ggpen/areas-agricolas",
  "/api/v1/fontes/ggpen/indices",
  "/api/v1/fontes/{id}/comparacao",
  "/api/v1/fontes/{id}/estado",
  "/api/v1/fontes/{id}/ingerir",
  "/api/v1/fontes/{id}/margens",
  "/api/v1/formatomapeamento",
  "/api/v1/granularidade",
  "/api/v1/indemnizacoes",
  "/api/v1/indemnizacoes/{id}/autorizar",
  "/api/v1/indemnizacoes/{id}/confirmar-pagamento-simulado",
  "/api/v1/indemnizacoes/{id}/retomar",
  "/api/v1/indemnizacoes/{id}/suspender",
  "/api/v1/locais-observacao",
  "/api/v1/locais-observacao/{id}/acumulado",
  "/api/v1/locais-observacao/{id}/climatologia",
  "/api/v1/locais-observacao/{id}/confirmar",
  "/api/v1/lotes",
  "/api/v1/lotes/{id}",
  "/api/v1/lotes/{id}/aceitar",
  "/api/v1/lotes/{id}/inspeccionar",
  "/api/v1/lotes/{id}/rejeitar",
  "/api/v1/lotes/{id}/reverter",
  "/api/v1/lotes/{id}/validar",
  "/api/v1/mapa/locais",
  "/api/v1/mapeamentos",
  "/api/v1/mapeamentos/{id}",
  "/api/v1/metodocalibracao",
  "/api/v1/metodopagamento",
  "/api/v1/missoes",
  "/api/v1/missoes/inspectores",
  "/api/v1/missoes/{id}",
  "/api/v1/missoes/{id}/cancelar",
  "/api/v1/missoes/{id}/check-in",
  "/api/v1/missoes/{id}/complementos",
  "/api/v1/missoes/{id}/contacto",
  "/api/v1/missoes/{id}/evidencias",
  "/api/v1/missoes/{id}/evidencias/{anexoId}",
  "/api/v1/missoes/{id}/evidencias/{anexoId}/conteudo",
  "/api/v1/missoes/{id}/impedimento",
  "/api/v1/missoes/{id}/iniciar",
  "/api/v1/missoes/{id}/preparacao",
  "/api/v1/missoes/{id}/proposta-visita",
  "/api/v1/missoes/{id}/relatorio",
  "/api/v1/missoes/{id}/relatorio/enviar",
  "/api/v1/missoes/{id}/relatorio/revisao",
  "/api/v1/missoes/{id}/relatorio/versoes",
  "/api/v1/missoes/{id}/visita/responder",
  "/api/v1/motivorevogacaosessao",
  "/api/v1/nivelzona",
  "/api/v1/notificacoes",
  "/api/v1/notificacoes-equipa",
  "/api/v1/notificacoes-equipa/{id}/lida",
  "/api/v1/notificacoes-inspector",
  "/api/v1/notificacoes-inspector/{id}/lida",
  "/api/v1/notificacoes/{id}/lida",
  "/api/v1/observacoes",
  "/api/v1/observacoes/exportar",
  "/api/v1/observacoes/importar",
  "/api/v1/origemcaso",
  "/api/v1/origemcoordenadas",
  "/api/v1/origemdados",
  "/api/v1/origemparametro",
  "/api/v1/pagamentos",
  "/api/v1/pagamentos-premio/{id}/simular-confirmacao",
  "/api/v1/pagamentos/{id}",
  "/api/v1/pagamentos/{id}/autorizar",
  "/api/v1/pagamentos/{id}/rejeitar",
  "/api/v1/painel/distribuicao",
  "/api/v1/painel/evolucao",
  "/api/v1/painel/indicadores",
  "/api/v1/painel/resumo",
  "/api/v1/papelfonte",
  "/api/v1/parametros",
  "/api/v1/parametros/importar",
  "/api/v1/parametros/modelo.csv",
  "/api/v1/parametros/pendentes",
  "/api/v1/parametros/pendentes/resumo",
  "/api/v1/parametros/{codigo}",
  "/api/v1/parametros/{codigo}/versoes",
  "/api/v1/parcelas",
  "/api/v1/parcelas/{id}",
  "/api/v1/parcelas/{id}/culturas",
  "/api/v1/parcelas/{id}/geometria",
  "/api/v1/parcelas/{id}/limites",
  "/api/v1/parcelas/{id}/zona",
  "/api/v1/passomissao",
  "/api/v1/perfilactor",
  "/api/v1/perfilutilizador",
  "/api/v1/prioridadecaso",
  "/api/v1/prioridadefila",
  "/api/v1/produtos",
  "/api/v1/produtos/{id}/versoes",
  "/api/v1/propostas",
  "/api/v1/propostas/{id}",
  "/api/v1/propostas/{id}/aceitar",
  "/api/v1/propostas/{id}/emitir",
  "/api/v1/propostas/{id}/pagamento",
  "/api/v1/propostas/{id}/pagamento/simular",
  "/api/v1/propostas/{id}/recusar",
  "/api/v1/propostas/{id}/vistoria",
  "/api/v1/provincia",
  "/api/v1/provincias",
  "/api/v1/qualidade/avaliar",
  "/api/v1/qualidade/conflitos",
  "/api/v1/qualidade/conflitos/{id}/resolver",
  "/api/v1/qualidade/resumo",
  "/api/v1/qualidadeobservacao",
  "/api/v1/referenciamargem",
  "/api/v1/referencias/{referencia}",
  "/api/v1/regiaoclimatica",
  "/api/v1/risco/acumulacao",
  "/api/v1/risco/localizacoes",
  "/api/v1/riscocoberto",
  "/api/v1/saudedados",
  "/api/v1/sincronizacao/estado",
  "/api/v1/tipocaso",
  "/api/v1/tipocontapagamento",
  "/api/v1/tipodecisaocaso",
  "/api/v1/tipoentidadeparametro",
  "/api/v1/tipoevento",
  "/api/v1/tipoeventocaso",
  "/api/v1/tipoeventoindice",
  "/api/v1/tipoeventoseguranca",
  "/api/v1/tipofonteagua",
  "/api/v1/tipofontechuva",
  "/api/v1/tipofontedados",
  "/api/v1/tipoimpedimento",
  "/api/v1/tipolocalobservacao",
  "/api/v1/tipomissao",
  "/api/v1/tiponotificacao",
  "/api/v1/tipotrabalho",
  "/api/v1/trabalhos",
  "/api/v1/trabalhos/recalcular-pentadas",
  "/api/v1/trabalhos/{id}",
  "/api/v1/trabalhos/{id}/cancelar",
  "/api/v1/unidadearea",
  "/api/v1/usopermitido",
  "/api/v1/utilizadores",
  "/api/v1/utilizadores/{id}",
  "/api/v1/utilizadores/{id}/estado",
  "/api/v1/visitas",
  "/health",
  "/health/ready",
  "/ready",
] as const

export type CaminhoApi = (typeof CAMINHOS_API)[number]

/** Métodos aceites por caminho. */
export const METODOS_API: Record<CaminhoApi, ReadonlyArray<'GET' | 'POST' | 'PUT' | 'DELETE' | 'PATCH'>> = {
  "/api/v1/agricultores": ['GET', 'POST'],
  "/api/v1/agricultores/{id}": ['GET'],
  "/api/v1/agricultores/{id}/conta-pagamento": ['GET', 'PUT'],
  "/api/v1/apolices": ['GET'],
  "/api/v1/apolices/{id}": ['GET'],
  "/api/v1/apolices/{id}/clima": ['GET'],
  "/api/v1/apolices/{id}/endossos": ['GET', 'POST'],
  "/api/v1/apolices/{id}/eventos": ['GET'],
  "/api/v1/apolices/{id}/explicacao": ['GET'],
  "/api/v1/apolices/{id}/indemnizacao/pagamento-simulado": ['POST'],
  "/api/v1/apolices/{id}/indice": ['GET'],
  "/api/v1/apolices/{id}/pagamentos": ['GET'],
  "/api/v1/assuntocaso": ['GET'],
  "/api/v1/atribuicoes": ['GET'],
  "/api/v1/atribuicoes/{id}/papel": ['PUT'],
  "/api/v1/auditoria": ['GET'],
  "/api/v1/auditoria/seguranca": ['GET'],
  "/api/v1/auth/alterar-palavra-passe": ['POST'],
  "/api/v1/auth/chaves/rodar": ['POST'],
  "/api/v1/auth/entrar": ['POST'],
  "/api/v1/auth/eu": ['GET'],
  "/api/v1/auth/registar": ['POST'],
  "/api/v1/auth/renovar": ['POST'],
  "/api/v1/auth/sair": ['POST'],
  "/api/v1/auth/token": ['POST'],
  "/api/v1/backtest": ['GET', 'POST'],
  "/api/v1/backtest/{id}": ['GET'],
  "/api/v1/calibracao": ['GET'],
  "/api/v1/calibracao/executar": ['POST'],
  "/api/v1/calibracao/{id}": ['GET'],
  "/api/v1/calibracao/{id}/propor-parametros": ['POST'],
  "/api/v1/camadas": ['GET', 'POST'],
  "/api/v1/camadas/{id}/contem": ['GET'],
  "/api/v1/casos": ['GET', 'POST'],
  "/api/v1/casos/{id}": ['GET', 'PUT'],
  "/api/v1/casos/{id}/anexos": ['GET', 'POST'],
  "/api/v1/casos/{id}/anexos/{anexoId}": ['DELETE'],
  "/api/v1/casos/{id}/anexos/{anexoId}/conteudo": ['GET'],
  "/api/v1/casos/{id}/atribuir-missao": ['POST'],
  "/api/v1/casos/{id}/decisao": ['POST'],
  "/api/v1/casos/{id}/mensagens": ['POST'],
  "/api/v1/casos/{id}/submeter": ['POST'],
  "/api/v1/casos/{id}/triagem": ['POST'],
  "/api/v1/catalogos": ['GET'],
  "/api/v1/catalogos/culturas": ['GET'],
  "/api/v1/catalogos/culturas-por-provincia": ['GET'],
  "/api/v1/catalogos/limites-piloto": ['GET'],
  "/api/v1/catalogos/municipios": ['GET'],
  "/api/v1/catalogos/provincias": ['GET'],
  "/api/v1/catalogos/regioes": ['GET'],
  "/api/v1/catalogos/unidades-area": ['GET'],
  "/api/v1/cobertura/mapa": ['GET'],
  "/api/v1/cobertura/resumo": ['GET'],
  "/api/v1/cobertura/zonas/{codigo}": ['GET'],
  "/api/v1/cobrancas": ['GET'],
  "/api/v1/consenso": ['GET'],
  "/api/v1/contratos/{nome}": ['GET'],
  "/api/v1/cotacoes": ['POST'],
  "/api/v1/cultura": ['GET'],
  "/api/v1/culturas": ['GET'],
  "/api/v1/dados/estado": ['GET'],
  "/api/v1/demo": ['DELETE'],
  "/api/v1/demo/carteira": ['POST'],
  "/api/v1/demo/fluxo/{cenario}": ['POST'],
  "/api/v1/demo/sessao": ['GET', 'DELETE'],
  "/api/v1/demo/sessao/apolices/{id}/avancar": ['POST'],
  "/api/v1/demo/sessao/apolices/{id}/chuva/{cenario}": ['POST'],
  "/api/v1/demo/sessao/apolices/{id}/falha": ['POST'],
  "/api/v1/demo/sessao/apolices/{id}/reenviar": ['POST'],
  "/api/v1/demo/sessao/parcelas/{parcelaId}/apolice": ['POST'],
  "/api/v1/donoanexo": ['GET'],
  "/api/v1/ecras/apolice/{id}": ['GET'],
  "/api/v1/ecras/inicio-agricultor": ['GET'],
  "/api/v1/ecras/inspector-inicio": ['GET'],
  "/api/v1/ecras/painel-gestor": ['GET'],
  "/api/v1/escopoparametro": ['GET'],
  "/api/v1/estacoes": ['GET'],
  "/api/v1/estacoes/importar": ['POST'],
  "/api/v1/estacoes/nossa": ['GET'],
  "/api/v1/estacoes/{id}/estado": ['PUT'],
  "/api/v1/estacoes/{id}/lacunas": ['GET'],
  "/api/v1/estacoes/{id}/observacoes": ['GET'],
  "/api/v1/estacoes/{id}/qualidade": ['GET'],
  "/api/v1/estacoes/{id}/serie": ['GET'],
  "/api/v1/estadoapolice": ['GET'],
  "/api/v1/estadocalibracao": ['GET'],
  "/api/v1/estadocaso": ['GET'],
  "/api/v1/estadocobertura": ['GET'],
  "/api/v1/estadocoberturaapolice": ['GET'],
  "/api/v1/estadocobranca": ['GET'],
  "/api/v1/estadoconflitoobservacao": ['GET'],
  "/api/v1/estadoconsensojanela": ['GET'],
  "/api/v1/estadoeventosinistro": ['GET'],
  "/api/v1/estadofonte": ['GET'],
  "/api/v1/estadoindemnizacao": ['GET'],
  "/api/v1/estadolocalizacao": ['GET'],
  "/api/v1/estadolocalobservacao": ['GET'],
  "/api/v1/estadolote": ['GET'],
  "/api/v1/estadomapeamento": ['GET'],
  "/api/v1/estadomargem": ['GET'],
  "/api/v1/estadomissao": ['GET'],
  "/api/v1/estadopacote": ['GET'],
  "/api/v1/estadopagamentoindemnizacao": ['GET'],
  "/api/v1/estadopagamentopremio": ['GET'],
  "/api/v1/estadoparametro": ['GET'],
  "/api/v1/estadopasso": ['GET'],
  "/api/v1/estadoproposta": ['GET'],
  "/api/v1/estadoqualidadeobservacao": ['GET'],
  "/api/v1/estadorelatoriomissao": ['GET'],
  "/api/v1/estadotrabalho": ['GET'],
  "/api/v1/estadoutilizador": ['GET'],
  "/api/v1/estadoversao": ['GET'],
  "/api/v1/estadovisita": ['GET'],
  "/api/v1/estadovistoria": ['GET'],
  "/api/v1/eventos": ['GET'],
  "/api/v1/eventos/duplicados": ['GET'],
  "/api/v1/eventos/gerar": ['POST'],
  "/api/v1/eventos/gerar-automatico": ['POST'],
  "/api/v1/eventos/ggpen/alerta": ['POST'],
  "/api/v1/eventos/inamet/chuva": ['POST'],
  "/api/v1/eventos/inamet/quarentena": ['GET'],
  "/api/v1/eventos/inamet/quarentena/{id}/decisao": ['POST'],
  "/api/v1/eventos/inamet/temperaturas/{estacaoId}": ['GET'],
  "/api/v1/eventos/monitorizacao": ['GET'],
  "/api/v1/eventos/risco-base": ['GET'],
  "/api/v1/eventos/sinistros": ['GET'],
  "/api/v1/eventos/{id}": ['GET'],
  "/api/v1/eventos/{id}/decisao": ['POST'],
  "/api/v1/eventos/{id}/evidencia": ['GET'],
  "/api/v1/eventos/{id}/pagamento-simulado": ['POST'],
  "/api/v1/eventos/{id}/pagamento-simulado/confirmar": ['POST'],
  "/api/v1/eventos/{id}/recalculo": ['GET'],
  "/api/v1/eventos/{id}/reproduzir": ['GET'],
  "/api/v1/explicacao": ['GET'],
  "/api/v1/fazendas": ['GET', 'POST'],
  "/api/v1/fazendas/{id}": ['GET', 'PUT'],
  "/api/v1/ficheiros-dados": ['GET', 'POST'],
  "/api/v1/ficheiros/{hash}/uso": ['PUT'],
  "/api/v1/fila-trabalho": ['GET'],
  "/api/v1/fila-trabalho/contagem": ['GET'],
  "/api/v1/fontes": ['GET', 'POST'],
  "/api/v1/fontes/chirps/importar": ['POST'],
  "/api/v1/fontes/ggpen/areas-agricolas": ['GET', 'POST'],
  "/api/v1/fontes/ggpen/indices": ['GET', 'POST'],
  "/api/v1/fontes/{id}/comparacao": ['GET'],
  "/api/v1/fontes/{id}/estado": ['PUT'],
  "/api/v1/fontes/{id}/ingerir": ['POST'],
  "/api/v1/fontes/{id}/margens": ['GET', 'POST'],
  "/api/v1/formatomapeamento": ['GET'],
  "/api/v1/granularidade": ['GET'],
  "/api/v1/indemnizacoes": ['GET'],
  "/api/v1/indemnizacoes/{id}/autorizar": ['POST'],
  "/api/v1/indemnizacoes/{id}/confirmar-pagamento-simulado": ['POST'],
  "/api/v1/indemnizacoes/{id}/retomar": ['POST'],
  "/api/v1/indemnizacoes/{id}/suspender": ['POST'],
  "/api/v1/locais-observacao": ['GET'],
  "/api/v1/locais-observacao/{id}/acumulado": ['GET'],
  "/api/v1/locais-observacao/{id}/climatologia": ['GET'],
  "/api/v1/locais-observacao/{id}/confirmar": ['POST'],
  "/api/v1/lotes": ['GET', 'POST'],
  "/api/v1/lotes/{id}": ['GET'],
  "/api/v1/lotes/{id}/aceitar": ['POST'],
  "/api/v1/lotes/{id}/inspeccionar": ['POST'],
  "/api/v1/lotes/{id}/rejeitar": ['POST'],
  "/api/v1/lotes/{id}/reverter": ['POST'],
  "/api/v1/lotes/{id}/validar": ['POST'],
  "/api/v1/mapa/locais": ['GET'],
  "/api/v1/mapeamentos": ['GET'],
  "/api/v1/mapeamentos/{id}": ['GET', 'PUT'],
  "/api/v1/metodocalibracao": ['GET'],
  "/api/v1/metodopagamento": ['GET'],
  "/api/v1/missoes": ['GET', 'POST'],
  "/api/v1/missoes/inspectores": ['GET'],
  "/api/v1/missoes/{id}": ['GET'],
  "/api/v1/missoes/{id}/cancelar": ['POST'],
  "/api/v1/missoes/{id}/check-in": ['POST'],
  "/api/v1/missoes/{id}/complementos": ['GET'],
  "/api/v1/missoes/{id}/contacto": ['GET'],
  "/api/v1/missoes/{id}/evidencias": ['GET', 'POST'],
  "/api/v1/missoes/{id}/evidencias/{anexoId}": ['DELETE'],
  "/api/v1/missoes/{id}/evidencias/{anexoId}/conteudo": ['GET'],
  "/api/v1/missoes/{id}/impedimento": ['POST'],
  "/api/v1/missoes/{id}/iniciar": ['POST'],
  "/api/v1/missoes/{id}/preparacao": ['POST'],
  "/api/v1/missoes/{id}/proposta-visita": ['POST'],
  "/api/v1/missoes/{id}/relatorio": ['GET', 'POST', 'PUT'],
  "/api/v1/missoes/{id}/relatorio/enviar": ['POST'],
  "/api/v1/missoes/{id}/relatorio/revisao": ['POST'],
  "/api/v1/missoes/{id}/relatorio/versoes": ['GET'],
  "/api/v1/missoes/{id}/visita/responder": ['POST'],
  "/api/v1/motivorevogacaosessao": ['GET'],
  "/api/v1/nivelzona": ['GET'],
  "/api/v1/notificacoes": ['GET'],
  "/api/v1/notificacoes-equipa": ['GET'],
  "/api/v1/notificacoes-equipa/{id}/lida": ['POST'],
  "/api/v1/notificacoes-inspector": ['GET'],
  "/api/v1/notificacoes-inspector/{id}/lida": ['POST'],
  "/api/v1/notificacoes/{id}/lida": ['POST'],
  "/api/v1/observacoes": ['GET'],
  "/api/v1/observacoes/exportar": ['GET'],
  "/api/v1/observacoes/importar": ['POST'],
  "/api/v1/origemcaso": ['GET'],
  "/api/v1/origemcoordenadas": ['GET'],
  "/api/v1/origemdados": ['GET'],
  "/api/v1/origemparametro": ['GET'],
  "/api/v1/pagamentos": ['GET'],
  "/api/v1/pagamentos-premio/{id}/simular-confirmacao": ['POST'],
  "/api/v1/pagamentos/{id}": ['GET'],
  "/api/v1/pagamentos/{id}/autorizar": ['POST'],
  "/api/v1/pagamentos/{id}/rejeitar": ['POST'],
  "/api/v1/painel/distribuicao": ['GET'],
  "/api/v1/painel/evolucao": ['GET'],
  "/api/v1/painel/indicadores": ['GET'],
  "/api/v1/painel/resumo": ['GET'],
  "/api/v1/papelfonte": ['GET'],
  "/api/v1/parametros": ['GET'],
  "/api/v1/parametros/importar": ['POST'],
  "/api/v1/parametros/modelo.csv": ['GET'],
  "/api/v1/parametros/pendentes": ['GET'],
  "/api/v1/parametros/pendentes/resumo": ['GET'],
  "/api/v1/parametros/{codigo}": ['GET', 'PUT'],
  "/api/v1/parametros/{codigo}/versoes": ['GET'],
  "/api/v1/parcelas": ['GET', 'POST'],
  "/api/v1/parcelas/{id}": ['GET', 'PUT'],
  "/api/v1/parcelas/{id}/culturas": ['GET', 'PUT'],
  "/api/v1/parcelas/{id}/geometria": ['PUT'],
  "/api/v1/parcelas/{id}/limites": ['GET'],
  "/api/v1/parcelas/{id}/zona": ['GET'],
  "/api/v1/passomissao": ['GET'],
  "/api/v1/perfilactor": ['GET'],
  "/api/v1/perfilutilizador": ['GET'],
  "/api/v1/prioridadecaso": ['GET'],
  "/api/v1/prioridadefila": ['GET'],
  "/api/v1/produtos": ['GET'],
  "/api/v1/produtos/{id}/versoes": ['GET', 'POST'],
  "/api/v1/propostas": ['GET', 'POST'],
  "/api/v1/propostas/{id}": ['GET'],
  "/api/v1/propostas/{id}/aceitar": ['POST'],
  "/api/v1/propostas/{id}/emitir": ['POST'],
  "/api/v1/propostas/{id}/pagamento": ['GET', 'POST'],
  "/api/v1/propostas/{id}/pagamento/simular": ['POST'],
  "/api/v1/propostas/{id}/recusar": ['POST'],
  "/api/v1/propostas/{id}/vistoria": ['POST'],
  "/api/v1/provincia": ['GET'],
  "/api/v1/provincias": ['GET'],
  "/api/v1/qualidade/avaliar": ['POST'],
  "/api/v1/qualidade/conflitos": ['GET'],
  "/api/v1/qualidade/conflitos/{id}/resolver": ['POST'],
  "/api/v1/qualidade/resumo": ['GET'],
  "/api/v1/qualidadeobservacao": ['GET'],
  "/api/v1/referenciamargem": ['GET'],
  "/api/v1/referencias/{referencia}": ['GET'],
  "/api/v1/regiaoclimatica": ['GET'],
  "/api/v1/risco/acumulacao": ['GET'],
  "/api/v1/risco/localizacoes": ['GET'],
  "/api/v1/riscocoberto": ['GET'],
  "/api/v1/saudedados": ['GET'],
  "/api/v1/sincronizacao/estado": ['GET'],
  "/api/v1/tipocaso": ['GET'],
  "/api/v1/tipocontapagamento": ['GET'],
  "/api/v1/tipodecisaocaso": ['GET'],
  "/api/v1/tipoentidadeparametro": ['GET'],
  "/api/v1/tipoevento": ['GET'],
  "/api/v1/tipoeventocaso": ['GET'],
  "/api/v1/tipoeventoindice": ['GET'],
  "/api/v1/tipoeventoseguranca": ['GET'],
  "/api/v1/tipofonteagua": ['GET'],
  "/api/v1/tipofontechuva": ['GET'],
  "/api/v1/tipofontedados": ['GET'],
  "/api/v1/tipoimpedimento": ['GET'],
  "/api/v1/tipolocalobservacao": ['GET'],
  "/api/v1/tipomissao": ['GET'],
  "/api/v1/tiponotificacao": ['GET'],
  "/api/v1/tipotrabalho": ['GET'],
  "/api/v1/trabalhos": ['GET'],
  "/api/v1/trabalhos/recalcular-pentadas": ['POST'],
  "/api/v1/trabalhos/{id}": ['GET'],
  "/api/v1/trabalhos/{id}/cancelar": ['POST'],
  "/api/v1/unidadearea": ['GET'],
  "/api/v1/usopermitido": ['GET'],
  "/api/v1/utilizadores": ['GET', 'POST'],
  "/api/v1/utilizadores/{id}": ['GET'],
  "/api/v1/utilizadores/{id}/estado": ['PUT'],
  "/api/v1/visitas": ['GET'],
  "/health": ['GET'],
  "/health/ready": ['GET'],
  "/ready": ['GET'],
}
