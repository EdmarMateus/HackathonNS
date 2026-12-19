using System.ComponentModel;

namespace CadeLabs.Domain.Enums;

/// <summary>Se uma localização de referência se pode vender nas condições-padrão (Anexo A.2 e A.3).</summary>
public enum EstadoLocalizacao
{
    [Description("Vendável")] Vendavel = 1,
    /// <summary>Taxa comercial acima do máximo: só com as alternativas do simulador.</summary>
    [Description("Acima da taxa máxima")] AcimaTaxaMaxima = 2,
    /// <summary>As duas fontes dão perdas esperadas muito diferentes: venda bloqueada.</summary>
    [Description("Revisão técnica")] RevisaoTecnica = 3,
    [Description("Dados insuficientes")] DadosInsuficientes = 4
}
