using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Parametros;

/// <summary>Códigos estáveis dos parâmetros actuariais lidos pelo código. Os valores vivem só na tabela parametros_actuariais.</summary>
public static class CodigosParametros
{
    /// <summary>|Viés médio| máximo (mm por pêntada) para uma fonte sair de sombra.</summary>
    public const string GateViesMaxMm = "FONTE_GATE_VIES_MAX_MM";
    /// <summary>Erro absoluto médio máximo (mm por pêntada).</summary>
    public const string GateEamMaxMm = "FONTE_GATE_EAM_MAX_MM";
    /// <summary>Correlação de Pearson mínima.</summary>
    public const string GateCorrelacaoMin = "FONTE_GATE_CORRELACAO_MIN";
    /// <summary>Completude mínima (% de pares local × pêntada com as duas fontes).</summary>
    public const string GateCompletudeMinPct = "FONTE_GATE_COMPLETUDE_MIN_PCT";
    /// <summary>Número mínimo de pêntadas comparadas (N).</summary>
    public const string GatePentadasMin = "FONTE_GATE_PENTADAS_MIN";

    public static readonly IReadOnlyList<string> Gate = [GateViesMaxMm, GateEamMaxMm, GateCorrelacaoMin, GateCompletudeMinPct, GatePentadasMin];

    // P3a: catálogo do produto (usado pelo P2, P3, P4, P6 e P14). Os valores vivem só na tabela; nascem Ilustrativos no seed.
    public const string NormalAnoInicio = "NORMAL_PERIODO_ANO_INICIO";
    public const string NormalAnoFim = "NORMAL_PERIODO_ANO_FIM";
    /// <summary>Estatística da normal, em percentil (50 = mediana).</summary>
    public const string NormalPercentil = "NORMAL_ESTATISTICA_PERCENTIL";

    // Anexo A: um só motor (risco, prémio, subscrição e eventos). Os valores vivem só na tabela; o seed traz os do anexo.
    /// <summary>Graus da tabela de A.5 (1 = ligeiro, 2 = moderado, 3 = severo).</summary>
    public static readonly IReadOnlyList<int> Graus = [1, 2, 3];
    public static string SecaLimitePct(int g) => $"SECA_{g}_LIMITE_PCT";
    public static string SecaIndemnizacaoPct(int g) => $"SECA_{g}_INDEMNIZACAO_PCT";
    public static string ExcessoLimitePct(int g) => $"EXCESSO_{g}_LIMITE_PCT";
    public static string ExcessoIndemnizacaoPct(int g) => $"EXCESSO_{g}_INDEMNIZACAO_PCT";

    /// <summary>Início e fim do período de cobertura (A.1), em MMDD: 1101 = 1 de Novembro.</summary>
    public static string PeriodoInicio(Cultura c, Provincia p) => $"PERIODO_{c}_{p}_INICIO".ToUpperInvariant();
    public static string PeriodoFim(Cultura c, Provincia p) => $"PERIODO_{c}_{p}_FIM".ToUpperInvariant();
    public static string CustoProducaoHa(Cultura c) => $"CUSTO_PRODUCAO_{c}_HA".ToUpperInvariant();

    /// <summary>Fases da cultura (FAO-56): duração em dias e coeficiente cultural. A soma das durações é o ciclo, que fixa o fim do período (A.1).</summary>
    public static readonly IReadOnlyList<string> Fases = ["INICIAL", "DESENVOLVIMENTO", "MEDIA", "FINAL"];
    public static string FaseDias(Cultura c, string fase) => $"FASE_{c}_{fase}_DIAS".ToUpperInvariant();
    public static string FaseKc(Cultura c, string fase) => $"KC_{c}_{fase}".ToUpperInvariant();
    /// <summary>Água de que a cultura precisa no ciclo inteiro, em mm. Só para explicar a chuva ao cliente: não entra no prémio.</summary>
    public static string NecessidadeAguaMin(Cultura c) => $"NECESSIDADE_AGUA_{c}_MIN_MM".ToUpperInvariant();
    public static string NecessidadeAguaMax(Cultura c) => $"NECESSIDADE_AGUA_{c}_MAX_MM".ToUpperInvariant();
    /// <summary>Desvio, em %, até ao qual a chuva fica só "um pouco" fora do intervalo.</summary>
    public const string NecessidadeAguaToleranciaPct = "NECESSIDADE_AGUA_TOLERANCIA_PCT";
    /// <summary>Dias entre o início típico das chuvas e a última sementeira que o período ainda cobre.</summary>
    public const string JanelaSementeiraDias = "JANELA_SEMENTEIRA_DIAS";

    /// <summary>A.4: % mínima da parcela em solo apto para a cultura (camadas do GGPN).</summary>
    public const string AptidaoParcelaMinPct = "APTIDAO_PARCELA_MIN_PCT";
    /// <summary>% de solo apto abaixo da qual a cultura não se oferece na província.</summary>
    public const string AptidaoProvinciaMinPct = "APTIDAO_PROVINCIA_MIN_PCT";
    /// <summary>NDVI anual mediano abaixo do qual o terreno não parece de cultivo.</summary>
    public const string NdviTerrenoMinimo = "NDVI_TERRENO_MINIMO";

    // Sinal GGPN (A.5): quando é que o GGPN confirma o evento do INAMET.
    public const string SinalSpiSeca = "SINAL_GGPN_SPI_SECA";
    public const string SinalSpiExcesso = "SINAL_GGPN_SPI_EXCESSO";
    public const string SinalPctSeca = "SINAL_GGPN_PCT_NORMAL_SECA";
    public const string SinalPctExcesso = "SINAL_GGPN_PCT_NORMAL_EXCESSO";
    public const string SinalNdviBaixo = "SINAL_GGPN_NDVI_BAIXO";
    public static IReadOnlyList<string> Sinal => [SinalSpiSeca, SinalSpiExcesso, SinalPctSeca, SinalPctExcesso, SinalNdviBaixo];

    /// <summary>λ do agravamento de risco (A.3): o normal e o prudente (série curta ou com satélite).</summary>
    public const string LambdaPadrao = "LAMBDA_PADRAO";
    public const string LambdaPrudente = "LAMBDA_PRUDENTE";
    public const string LambdaAnosMin = "LAMBDA_ANOS_MIN";
    public const string EncargoGestaoPct = "ENCARGO_GESTAO_PCT";
    public const string EncargoDistribuicaoPct = "ENCARGO_DISTRIBUICAO_PCT";
    public const string EncargoMargemPct = "ENCARGO_MARGEM_PCT";
    public const string TaxaComercialMaxPct = "TAXA_COMERCIAL_MAX_PCT";
    public const string PremioMinimoAoa = "PREMIO_MINIMO_AOA";
    public const string ImpostosPct = "IMPOSTOS_PCT";

    public const string ReferenciaRaioKm = "REFERENCIA_RAIO_KM";
    public const string ReferenciaDifAltitudeM = "REFERENCIA_DIF_ALTITUDE_M";
    public const string SerieAnoInicio = "RISCO_SERIE_ANO_INICIO";
    public const string SerieAnoFim = "RISCO_SERIE_ANO_FIM";
    public const string RiscoAnosMin = "RISCO_ANOS_MIN";
    public const string RiscoFaltasMaxPct = "RISCO_FALTAS_MAX_PCT";
    public const string RiscoDiferencaPeMaxPct = "RISCO_DIFERENCA_PE_MAX_PCT";

    public const string AreaToleranciaPct = "AREA_TOLERANCIA_PCT";
    public const string VendaFechoDias = "VENDA_FECHO_DIAS";
    /// <summary>1 = a NOSSA suspendeu as vendas (A.4: previsão sazonal desfavorável).</summary>
    public const string VendaSuspensa = "VENDA_SUSPENSA";
    public const string AcumulacaoCelulaAoa = "ACUMULACAO_CELULA_MAX_AOA";
    public const string AcumulacaoRegiaoAoa = "ACUMULACAO_REGIAO_MAX_AOA";

    /// <summary>Ajustes de subscrição: desligados (ACTIVO = 0) e neutros (FACTOR = 1) até o Gestor os ligar. Nunca mudam a indemnização.</summary>
    public const string AjusteAguaActivo = "AJUSTE_AGUA_ACTIVO";
    public const string AjusteAguaFactor = "AJUSTE_AGUA_FACTOR";
    public const string AjusteAptidaoActivo = "AJUSTE_APTIDAO_ACTIVO";
    public const string AjusteAptidaoFactor = "AJUSTE_APTIDAO_FACTOR";
    public const string AjusteNdviActivo = "AJUSTE_NDVI_ACTIVO";
    public const string AjusteNdviFactor = "AJUSTE_NDVI_FACTOR";
    public const string AjusteNdviMinimo = "AJUSTE_NDVI_MINIMO";

    // A.5 a A.7: quando se determina o evento, qualidade dos dados e pagamento.
    /// <summary>Dias até os dados de um dia se considerarem consolidados (também a espera depois do fim do período).</summary>
    public const string EventoConsolidacaoDias = "EVENTO_CONSOLIDACAO_DIAS";
    /// <summary>Dias depois do fim do período em que ainda se espera pela fonte principal; a seguir usa-se a de confirmação.</summary>
    public const string EventoEsperaMaxDias = "EVENTO_ESPERA_MAX_DIAS";
    public const string IndiceFaltasMaxPct = "INDICE_FALTAS_MAX_PCT";
    public const string IndiceFalhaMaxDias = "INDICE_FALHA_MAX_DIAS";
    public const string IndicePreenchimentoMaxPct = "INDICE_PREENCHIMENTO_MAX_PCT";
    public const string IndiceDiferencaFontesPp = "INDICE_DIFERENCA_FONTES_PP";
    public const string PagamentoPrazoDiasUteis = "PAGAMENTO_PRAZO_DIAS_UTEIS";

    /// <summary>Tabela de A.5: limites do índice e % de indemnização.</summary>
    public static IReadOnlyList<string> Tabela =>
        [.. Graus.SelectMany(g => new[] { SecaLimitePct(g), SecaIndemnizacaoPct(g), ExcessoLimitePct(g), ExcessoIndemnizacaoPct(g) })];

    /// <summary>Parâmetros do seguro comuns a todas as regiões e culturas.</summary>
    public static IReadOnlyList<string> Seguro =>
        [.. Tabela, LambdaPadrao, LambdaPrudente, LambdaAnosMin, EncargoGestaoPct, EncargoDistribuicaoPct, EncargoMargemPct,
         TaxaComercialMaxPct, PremioMinimoAoa, ImpostosPct, ReferenciaRaioKm, ReferenciaDifAltitudeM, SerieAnoInicio, SerieAnoFim,
         RiscoAnosMin, RiscoFaltasMaxPct, RiscoDiferencaPeMaxPct, NormalAnoInicio, NormalAnoFim, AreaToleranciaPct, VendaFechoDias,
         VendaSuspensa, AcumulacaoCelulaAoa, AcumulacaoRegiaoAoa, AjusteAguaActivo, AjusteAguaFactor, AjusteAptidaoActivo,
         AjusteAptidaoFactor, AjusteNdviActivo, AjusteNdviFactor, AjusteNdviMinimo, AptidaoParcelaMinPct, AptidaoProvinciaMinPct,
         NdviTerrenoMinimo];

    /// <summary>Códigos dos motores antigos (níveis próprios, carregamento, gatilho e saída do excesso). Já não se lêem: o seed retira-os de vigor.</summary>
    public static IReadOnlyList<string> Retirados =>
        [.. Graus.SelectMany(n => new[] { $"NIVEL_{n}_LIMITE_PCT_NORMAL", $"NIVEL_{n}_PERCENTIL", $"NIVEL_{n}_FREQUENCIA_ANOS", $"NIVEL_{n}_CAPITAL_PCT", $"NIVEL_{n}_PROBABILIDADE_PCT" }),
         "CARREGAMENTO_TOTAL_PCT", "CARREGAMENTO_ADMINISTRATIVO_PCT", "CARREGAMENTO_AQUISICAO_PCT", "CARREGAMENTO_MARGEM_PCT",
         "CARREGAMENTO_RESERVA_INCERTEZA_PCT", "CARREGAMENTO_RESSEGURO_PCT", "EXCESSO_GATILHO_PCT_NORMAL", "EXCESSO_SAIDA_PCT_NORMAL"];

    public const string CapitalMinAoa = "CAPITAL_MIN_AOA";
    public const string CapitalMaxAoa = "CAPITAL_MAX_AOA";
    public const string CotacaoValidadeDias = "COTACAO_VALIDADE_DIAS";
    public const string DadosCompletudeMinPct = "DADOS_COMPLETUDE_MIN_PCT";
    public const string DadosAtrasoMaxDias = "DADOS_ATRASO_MAX_DIAS";
    public const string ChuvaTetoDiarioMm = "CHUVA_TETO_DIARIO_MM";
    public const string FontesToleranciaMm = "FONTES_TOLERANCIA_MM";
    /// <summary>Margem de erro por omissão; por fonte e região usa escopo Regiao (TODO(P3a) no seed).</summary>
    public const string MargemErroFonteMm = "MARGEM_ERRO_FONTE_MM";
    public const string AprovacaoAutomaticaLimiarAoa = "APROVACAO_AUTOMATICA_LIMIAR_AOA";
    public const string VegetacaoAnomaliaLimiar = "VEGETACAO_ANOMALIA_LIMIAR";
    // Critérios de homologação de fontes: os cinco FONTE_GATE_* acima.

    // Cobertura por zona (P1g, nível província). Provisórios: por confirmar com a NOSSA.
    /// <summary>Anos de série mínimos de uma estação validada para a província contar como EstacaoParcial.</summary>
    public const string CoberturaSerieAnosMin = "COBERTURA_SERIE_ANOS_MIN";
    /// <summary>Completude mínima da série dessa estação (% de dias com valor entre o primeiro e o último dia).</summary>
    public const string CoberturaCompletudeMinPct = "COBERTURA_COMPLETUDE_MIN_PCT";
    /// <summary>Distância máxima (km) da lavra à estação mais próxima que conta para a cobertura.</summary>
    public const string CoberturaRaioEstacaoKm = "COBERTURA_RAIO_ESTACAO_KM";
    /// <summary>Acima desta % de observações Suspeito a estação junta um alerta de qualidade ao estado.</summary>
    public const string CoberturaSuspeitosMaxPct = "COBERTURA_SUSPEITOS_MAX_PCT";
    /// <summary>Estado mínimo para vender (1 SemDados, 2 SoGrelha, 3 EstacaoParcial, 4 Calibrada).</summary>
    public const string CoberturaMinimaProduto = "COBERTURA_MINIMA_PRODUTO";

    /// <summary>1 = vender também com só grelha (ZONA_SO_GRELHA deixa de bloquear); 0 por omissão (fecho T6).</summary>
    public const string CoberturaAceitaSoGrelha = "COBERTURA_ACEITA_SO_GRELHA";

    public static IReadOnlyList<string> Cobertura =>
        [CoberturaSerieAnosMin, CoberturaCompletudeMinPct, CoberturaRaioEstacaoKm, CoberturaSuspeitosMaxPct, CoberturaMinimaProduto,
         CoberturaAceitaSoGrelha];

    // Fecho dos dados (D1, D3, D8, D9). Ilustrativos: a NOSSA não deu estes números (o "nível crítico" dos documentos é a
    // prioridade Crítica do INAMET, do GGPEN e do modelo combinado, sem limiares). Os críticos de completude e atraso são os
    // DADOS_COMPLETUDE_MIN_PCT e DADOS_ATRASO_MAX_DIAS que já existiam.
    /// <summary>Chuva diária acima da qual a observação fica Suspeita (não rejeitada: pode ser um evento extremo real).</summary>
    public const string QualidadeMaxDiarioMm = "QUALIDADE_MAX_DIARIO_MM";
    /// <summary>Dias seguidos com 0 na época das chuvas da região a partir dos quais os zeros ficam Suspeitos.</summary>
    public const string QualidadeZerosSeguidosMax = "QUALIDADE_ZEROS_SEGUIDOS_MAX";
    /// <summary>Dias seguidos com o mesmo valor (diferente de 0) a partir dos quais ficam Suspeitos.</summary>
    public const string QualidadeRepetidosMax = "QUALIDADE_REPETIDOS_MAX";
    /// <summary>1 = as observações Suspeitas entram nas pêntadas e na climatologia; 0 (omissão) = só as Válidas.</summary>
    public const string QualidadePentadasAceitaSuspeita = "QUALIDADE_PENTADAS_ACEITA_SUSPEITA";
    /// <summary>Completude (últimos FRESCURA_JANELA_DIAS) abaixo da qual a estação ou fonte fica Degradada.</summary>
    public const string QualidadeCompletudeDegradadaPct = "QUALIDADE_COMPLETUDE_DEGRADADA_PCT";
    /// <summary>Dias sem dados novos a partir dos quais a estação ou fonte fica Degradada (Crítica: DADOS_ATRASO_MAX_DIAS).</summary>
    public const string FrescuraDegradadaDias = "FRESCURA_DEGRADADA_DIAS";
    /// <summary>Janela (dias até hoje) em que se mede a completude para a saúde dos dados.</summary>
    public const string FrescuraJanelaDias = "FRESCURA_JANELA_DIAS";
    /// <summary>Anos de série abaixo dos quais o backtest devolve AMOSTRA_PEQUENA em vez de números.</summary>
    public const string CalibracaoAnosMin = "CALIBRACAO_ANOS_MIN";
    /// <summary>Pares (local × pêntada) mínimos para a calibração de uma fonte numa região produzir uma margem.</summary>
    public const string CalibracaoParesMin = "CALIBRACAO_PARES_MIN";
    /// <summary>Pêntada "seca" para a concordância na detecção de eventos entre fontes (mm).</summary>
    public const string CalibracaoPentadaSecaMm = "CALIBRACAO_PENTADA_SECA_MM";
    /// <summary>1 = um NDVI anómalo pode suspender um pagamento; 0 (omissão): o NDVI é só evidência. Decisão da NOSSA por tomar.</summary>
    public const string NdviPodeSuspenderPagamento = "NDVI_PODE_SUSPENDER_PAGAMENTO";

    public static IReadOnlyList<string> Qualidade =>
        [QualidadeMaxDiarioMm, QualidadeZerosSeguidosMax, QualidadeRepetidosMax, QualidadePentadasAceitaSuspeita,
         QualidadeCompletudeDegradadaPct, FrescuraDegradadaDias, FrescuraJanelaDias, DadosCompletudeMinPct, DadosAtrasoMaxDias];

    /// <summary>Parâmetros que entram no prémio (publicar produto, simular, cotar, emitir). Registados em LigacaoParametro (T1).</summary>
    public static IReadOnlyList<string> Premio => [.. Seguro, CapitalMinAoa, CapitalMaxAoa, CotacaoValidadeDias];

    /// <summary>Parâmetros que entram na decisão de um evento (sinistro).</summary>
    public static IReadOnlyList<string> Evento =>
        [.. Tabela, EventoConsolidacaoDias, EventoEsperaMaxDias, IndiceFaltasMaxPct, IndiceFalhaMaxDias, IndicePreenchimentoMaxPct,
         IndiceDiferencaFontesPp, PagamentoPrazoDiasUteis, MargemErroFonteMm, AprovacaoAutomaticaLimiarAoa, .. Sinal];

    /// <summary>Regras comerciais que o Gestor muda no ecrã "Preço e cobertura". Só valem para os seguros seguintes.</summary>
    public static IReadOnlyList<string> Configuraveis =>
        [LambdaPadrao, LambdaPrudente, LambdaAnosMin, EncargoGestaoPct, EncargoDistribuicaoPct, EncargoMargemPct, ImpostosPct,
         TaxaComercialMaxPct, PremioMinimoAoa, .. Tabela, AprovacaoAutomaticaLimiarAoa, PagamentoPrazoDiasUteis,
         CustoProducaoHa(Cultura.Milho), CustoProducaoHa(Cultura.Feijao), CustoProducaoHa(Cultura.BatataDoce), CapitalMinAoa, CapitalMaxAoa,
         AreaToleranciaPct, AcumulacaoCelulaAoa, AcumulacaoRegiaoAoa, VendaFechoDias, CotacaoValidadeDias, VendaSuspensa];
}
