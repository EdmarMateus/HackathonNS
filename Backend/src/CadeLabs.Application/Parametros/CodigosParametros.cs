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
}
