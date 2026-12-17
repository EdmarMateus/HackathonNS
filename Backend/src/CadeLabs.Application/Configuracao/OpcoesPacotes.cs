namespace CadeLabs.Application.Configuracao;

/// <summary>
/// Secção "Pacotes": importação de pacotes de ficheiros (uma pasta por província, um CSV por estação).
/// Os limiares são pontos de partida [A CONFIRMAR] com a NOSSA e o INAMET: só sinalizam para revisão, nunca alteram valores.
/// </summary>
public class OpcoesPacotes
{
    /// <summary>Fonte a que pertencem os pacotes quando o pedido não indica fonteId (a do seed).</summary>
    public string CodigoFonte { get; set; } = "NOSSA_ESTACOES";
    /// <summary>
    /// Fecho dos dados (D4): códigos de falta somados aos de qualquer mapeamento de pacote (-999, NA). A célula vazia já conta.
    /// [A CONFIRMAR] com a NOSSA: outros códigos (9999, -99).
    /// </summary>
    public string[] CodigosEmFaltaAdicionais { get; set; } = ["-999", "NA"];
    /// <summary>Zeros seguidos na época das chuvas a partir dos quais se suspeita de falta codificada como zero (exemplo do pedido: 30).</summary>
    public int DiasZerosSeguidosSuspeitos { get; set; } = 30;
    /// <summary>Meses da época das chuvas para a procura de zeros suspeitos (exemplo do pedido: Novembro a Março).</summary>
    public int[] MesesChuvosos { get; set; } = [11, 12, 1, 2, 3];
    /// <summary>Diferença (pontos percentuais) entre o dia da semana com mais zeros e o com menos que gera alerta.</summary>
    public decimal DesvioZerosDiaSemanaPp { get; set; } = 10m;
    /// <summary>Dias com valor por dia da semana para a comparação contar.</summary>
    public int MinimoDiasPorDiaSemana { get; set; } = 100;
    /// <summary>Um valor é sobre-representado (candidato a degrau) se aparece pelo menos este múltiplo da média dos vizinhos (±1 a ±3 passos)...</summary>
    public decimal FactorSobreRepresentacao { get; set; } = 3m;
    /// <summary>...e pelo menos este número de vezes.</summary>
    public int MinimoOcorrenciasSobreRepresentado { get; set; } = 10;
    /// <summary>Um ano conta como completo a partir desta completude (%).</summary>
    public decimal CompletudeMinimaAnoPct { get; set; } = 80m;
    /// <summary>Distância máxima à capital da província da pasta antes de alertar (sem polígonos das províncias).</summary>
    public double DistanciaMaximaCapitalKm { get; set; } = 300;
    /// <summary>Duas estações a menos disto (km) são possíveis duplicados.</summary>
    public double DistanciaDuplicadoKm { get; set; } = 10;
    /// <summary>Séries quase idênticas: percentagem de dias iguais (só dias em que pelo menos uma tem chuva).</summary>
    public decimal PercentagemIguaisDuplicado { get; set; } = 90m;
    /// <summary>Séries quase idênticas: correlação de Pearson nos mesmos dias.</summary>
    public double CorrelacaoDuplicado { get; set; } = 0.95;
    /// <summary>Dias comparáveis mínimos para comparar séries.</summary>
    public int MinimoDiasComunsDuplicado { get; set; } = 365;
    /// <summary>Mesma estação (mesmo código) com coordenadas diferentes acima disto (graus): não se reconhece sozinho.</summary>
    public double ToleranciaMesmaEstacaoGraus { get; set; } = 0.001;
}
