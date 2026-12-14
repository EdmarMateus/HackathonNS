using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

/// <summary>
/// Resultado gravado de uma comparação: quanto uma fonte se afasta da referência numa região e período.
/// Uma linha por fonte, região e período. O gate de homologação lê sempre uma linha gravada (nunca um cálculo na hora)
/// e a decisão de papel guarda o Id da linha usada. Com Referencia = EntreFontes mede discordância, não erro.
/// O P2 estende esta entidade (AvaliacaoFonte, zona limítrofe) sem a recriar nem mudar os campos.
/// </summary>
public class MargemErroFonte : BaseEntity
{
    public Guid FonteDadosId { get; set; }
    /// <summary>Fonte usada como referência na comparação.</summary>
    public Guid? ReferenciaFonteDadosId { get; set; }
    public RegiaoClimatica Regiao { get; set; }
    public Granularidade Granularidade { get; set; } = Granularidade.Pentada;
    /// <summary>Média de fonte − referência, em mm por período.</summary>
    public decimal? ViesMedioMm { get; set; }
    /// <summary>Erro absoluto médio, em mm por período.</summary>
    public decimal? EamMm { get; set; }
    /// <summary>Raiz do erro quadrático médio, em mm por período.</summary>
    public decimal? RmseMm { get; set; }
    public decimal? Correlacao { get; set; }
    /// <summary>Número de pares (local × período) com as duas fontes.</summary>
    public int N { get; set; }
    public ReferenciaMargem Referencia { get; set; }
    public DateOnly PeriodoReferenciaInicio { get; set; }
    public DateOnly PeriodoReferenciaFim { get; set; }
    public EstadoMargem Estado { get; set; } = EstadoMargem.Proposta;
    /// <summary>Pares com as duas fontes ÷ todos os pares (local × período), em %.</summary>
    public decimal CompletudePct { get; set; }
    /// <summary>Pêntadas (local × pêntada) no período comparado.</summary>
    public int NumeroPentadas { get; set; }
    /// <summary>Fórmula e janela usadas (texto curto).</summary>
    public string Metodo { get; set; } = string.Empty;
    public string CalculadoPor { get; set; } = string.Empty;
}
