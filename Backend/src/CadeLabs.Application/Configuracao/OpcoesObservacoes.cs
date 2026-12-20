namespace CadeLabs.Application.Configuracao;

/// <summary>
/// Leitura e validação de observações (secção "Observacoes" do appsettings). Os valores por omissão arrancam sem configuração.
/// Os códigos de valor em falta ficam aqui e não no código (regra 20). O formato das datas é o do contrato (UTC, ISO 8601).
/// </summary>
public class OpcoesObservacoes
{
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

/// <summary>Limites das camadas geográficas recebidas (secção "Onboarding" do appsettings).</summary>
public class OpcoesOnboarding
{
    /// <summary>Exemplos por aviso.</summary>
    public int MaxExemplos { get; set; } = 5;
    public int MaxBytesPorLote { get; set; } = 25 * 1024 * 1024;
}
