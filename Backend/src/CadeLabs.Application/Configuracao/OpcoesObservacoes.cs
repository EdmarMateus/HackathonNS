namespace CadeLabs.Application.Configuracao;

/// <summary>
/// Leitura e validação de observações (secção "Observacoes" do appsettings). Os valores por omissão arrancam sem configuração.
/// Os códigos de valor em falta ficam aqui e não no código (regra 20). O formato das datas é o do contrato (UTC, ISO 8601).
/// </summary>
public class OpcoesObservacoes
{
    /// <summary>Adaptador usado por POST /observacoes/importar (ficheiros já no contrato, com várias fontes).</summary>
    public string AdaptadorImportacao { get; set; } = "ImportadorFicheiro";
    /// <summary>
    /// Diferença máxima, em graus, entre as coordenadas de um local já registado e as que chegam no contrato.
    /// 0,0001° ≈ 11 m: só apanha o mesmo código usado para um sítio diferente, não arredondamentos de escrita.
    /// </summary>
    public double ToleranciaCoordenadasGraus { get; set; } = 0.0001;
    /// <summary>Período máximo de GET /fontes/{id}/comparacao (10 anos de pêntadas, limite de desempenho).</summary>
    public int MaxDiasComparacao { get; set; } = 3660;
    /// <summary>Textos que significam "valor em falta" na coluna mm (a célula vazia é sempre em falta).</summary>
    public string[] CodigosEmFalta { get; set; } = ["NA", "NaN", "-999", "-9999"];
    /// <summary>
    /// Limite de plausibilidade por dia, só para apanhar erros grosseiros (unidade trocada, vírgula a mais).
    /// 2000 mm/dia fica acima do recorde mundial medido (1825 mm em 24 h, Foc-Foc, Reunião, 1966; registo da OMM).
    /// </summary>
    public decimal LimiteMmPorDia { get; set; } = 2000m;
    /// <summary>Casas decimais aceites em mm. Não se arredonda na entrada: valores com mais casas são recusados.</summary>
    public int MaxCasasDecimaisMm { get; set; } = 4;
    public int MaxLinhasPorFicheiro { get; set; } = 20_000;
    public int MaxBytesPorFicheiro { get; set; } = 5 * 1024 * 1024;
}

/// <summary>Cenários da fonte simulada (secção "FonteSimulada"). Por omissão, os roteiros de chuva da demo.</summary>
public class OpcoesFonteSimulada
{
    public string Fonte { get; set; } = "SIMULADA";
    public string Versao { get; set; } = "cenarios-v1";
    public List<CenarioChuvaSimulada> Cenarios { get; set; } =
    [
        new()
        {
            Nome = "Seca na floração (cenário A da demo)",
            Local = "INAMET-LUBANGO",
            Inicio = new DateOnly(2026, 11, 1),
            Milimetros = [.. Demo.RoteirosChuva.Fase1.Concat(Demo.RoteirosChuva.Fase2CenarioA).Select(m => (decimal?)m)]
        },
        new()
        {
            Nome = "Chuva normal (cenário B da demo)",
            Local = "INAMET-HUAMBO",
            Inicio = new DateOnly(2026, 11, 1),
            Milimetros = [.. Demo.RoteirosChuva.Fase1.Concat(Demo.RoteirosChuva.Fase2CenarioB).Select(m => (decimal?)m)]
        }
    ];
}

/// <summary>Chuva diária a partir de <see cref="Inicio"/> (um valor por dia; nulo = em falta).</summary>
public class CenarioChuvaSimulada
{
    public string Nome { get; set; } = string.Empty;
    public string Local { get; set; } = string.Empty;
    public DateOnly Inicio { get; set; }
    public List<decimal?> Milimetros { get; set; } = [];
}

/// <summary>
/// Limiares de qualidade do onboarding de fontes (secção "Onboarding" do appsettings). Só avisam: nunca corrigem um valor
/// nem decidem pagamentos (esses números vivem em ParametroActuarial). Os valores por omissão arrancam sem configuração.
/// </summary>
public class OpcoesOnboarding
{
    /// <summary>Salto improvável: um dia com pelo menos isto (mm)...</summary>
    public decimal SaltoMinimoMm { get; set; } = 100m;
    /// <summary>...e pelo menos este múltiplo da média dos dias com chuva do mesmo local.</summary>
    public decimal SaltoFactorMediaDiasHumidos { get; set; } = 8m;
    /// <summary>Unidade suspeita: total anual máximo de um local abaixo disto (mm), contando só anos com dias suficientes.</summary>
    public decimal UnidadeSuspeitaTotalAnualMm { get; set; } = 100m;
    /// <summary>Dias com valor num ano para o total anual contar no teste da unidade.</summary>
    public int DiasMinimosAnoParaUnidade { get; set; } = 180;
    /// <summary>Em ficheiros curtos (sem nenhum ano completo): máximo diário abaixo disto (na unidade do ficheiro) sugere polegadas.</summary>
    public decimal MaximoDiarioSuspeitoPolegadas { get; set; } = 5m;
    /// <summary>Dois códigos de estação a menos disto (graus) contam como o mesmo ponto (≈ 55 m).</summary>
    public double ToleranciaMesmoPontoGraus { get; set; } = 0.0005;
    /// <summary>Exemplos por verificação no relatório.</summary>
    public int MaxExemplos { get; set; } = 5;
    /// <summary>Tamanho máximo de um lote (bytes). Formatos grandes passam pelo extractor para o canónico.</summary>
    public int MaxBytesPorLote { get; set; } = 25 * 1024 * 1024;
    /// <summary>Códigos de valor em falta procurados na inspecção (o mapeamento diz quais valem).</summary>
    public string[] CodigosFaltaConhecidos { get; set; } = ["-9999", "-999", "-99", "-99.9", "-999.9", "NA", "N/A", "NaN", "ND", "-", "*", "M", "S/D", ""];
}
