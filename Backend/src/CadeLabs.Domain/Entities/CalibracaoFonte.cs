using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

/// <summary>
/// Correcção do viés de uma fonte numa região, medida contra uma referência num período. Os milímetros originais
/// nunca se alteram: o valor calibrado guarda-se ao lado (<see cref="ObservacaoPrecipitacao.MilimetrosCalibrados"/>).
/// Única por fonte + região + versão.
/// </summary>
public class CalibracaoFonte : BaseEntity
{
    public Guid FonteDadosId { get; set; }
    public RegiaoClimatica Regiao { get; set; }
    public MetodoCalibracao Metodo { get; set; } = MetodoCalibracao.Nenhuma;
    /// <summary>Parâmetros do método em JSON. FactorMultiplicativo: { "factor": 1.08 }.</summary>
    public string ParametrosJson { get; set; } = "{}";
    /// <summary>Período usado para medir a calibração (início e fim incluídos).</summary>
    public DateOnly PeriodoReferenciaInicio { get; set; }
    public DateOnly PeriodoReferenciaFim { get; set; }
    public string Versao { get; set; } = string.Empty;
    public EstadoCalibracao Estado { get; set; } = EstadoCalibracao.Rascunho;
    /// <summary>Contra que referência e com que resultado foi medida (texto para a auditoria).</summary>
    public string? Justificacao { get; set; }
}
