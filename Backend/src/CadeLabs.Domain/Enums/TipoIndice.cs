using System.ComponentModel;

namespace CadeLabs.Domain.Enums;

/// <summary>Índice usado numa fase do produto.</summary>
public enum TipoIndice
{
    /// <summary>Chuva acumulada na fase (mm). Paga quando fica ABAIXO do gatilho.</summary>
    [Description("Chuva acumulada")] AcumuladaMm = 1,
    /// <summary>Consecutive Dry Days: maior sequência de dias seguidos com menos de 1 mm. Paga quando fica ACIMA do gatilho.</summary>
    [Description("Dias secos seguidos (CDD)")] Cdd = 2,
    /// <summary>Standardized Precipitation Index. Ainda não disponível: falta a série histórica.</summary>
    [Description("Índice padronizado de precipitação (SPI)")] Spi = 3,
    /// <summary>Chuva acumulada em excesso na fase (mm). Paga quando fica ACIMA do gatilho.</summary>
    [Description("Excesso de chuva acumulada")] ExcessoMm = 4
}
