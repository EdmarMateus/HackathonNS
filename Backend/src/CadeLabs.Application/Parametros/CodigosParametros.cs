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

    /// <summary>Níveis de seca do produto (1 = ligeiro … 3 = severo).</summary>
    public static readonly IReadOnlyList<int> Niveis = [1, 2, 3];
    public static string NivelLimitePctNormal(int n) => $"NIVEL_{n}_LIMITE_PCT_NORMAL";
    public static string NivelPercentil(int n) => $"NIVEL_{n}_PERCENTIL";
    public static string NivelFrequenciaAnos(int n) => $"NIVEL_{n}_FREQUENCIA_ANOS";
    public static string NivelCapitalPct(int n) => $"NIVEL_{n}_CAPITAL_PCT";
    public static string NivelProbabilidadePct(int n) => $"NIVEL_{n}_PROBABILIDADE_PCT";

    public const string CarregamentoTotalPct = "CARREGAMENTO_TOTAL_PCT";
    public const string CarregamentoAdministrativoPct = "CARREGAMENTO_ADMINISTRATIVO_PCT";
    public const string CarregamentoAquisicaoPct = "CARREGAMENTO_AQUISICAO_PCT";
    public const string CarregamentoMargemPct = "CARREGAMENTO_MARGEM_PCT";
    public const string CarregamentoReservaIncertezaPct = "CARREGAMENTO_RESERVA_INCERTEZA_PCT";
    public const string CarregamentoResseguroPct = "CARREGAMENTO_RESSEGURO_PCT";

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

    /// <summary>Excesso de chuva: começa a pagar acima desta % da normal (escopo Produto: o produto de excesso).</summary>
    public const string ExcessoGatilhoPctNormal = "EXCESSO_GATILHO_PCT_NORMAL";
    /// <summary>Excesso de chuva: a partir desta % da normal paga o capital todo (escopo Produto).</summary>
    public const string ExcessoSaidaPctNormal = "EXCESSO_SAIDA_PCT_NORMAL";

    /// <summary>Regra do evento dos produtos de excesso de chuva (fotografada na proposta, como os níveis da seca).</summary>
    public static IReadOnlyList<string> Excesso => [ExcessoGatilhoPctNormal, ExcessoSaidaPctNormal];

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

    /// <summary>Parâmetros que entram no prémio (publicar produto, simular, cotar, emitir). Registados em LigacaoParametro (T1).</summary>
    public static IReadOnlyList<string> Premio =>
        [.. Niveis.SelectMany(n => new[] { NivelLimitePctNormal(n), NivelCapitalPct(n), NivelProbabilidadePct(n) }),
         CarregamentoTotalPct, CapitalMinAoa, CapitalMaxAoa, CotacaoValidadeDias, NormalAnoInicio, NormalAnoFim, NormalPercentil];

    /// <summary>Parâmetros que entram na decisão de um evento (sinistro).</summary>
    public static IReadOnlyList<string> Evento =>
        [.. Niveis.SelectMany(n => new[] { NivelLimitePctNormal(n), NivelCapitalPct(n) }),
         MargemErroFonteMm, FontesToleranciaMm, DadosCompletudeMinPct, AprovacaoAutomaticaLimiarAoa];
}
