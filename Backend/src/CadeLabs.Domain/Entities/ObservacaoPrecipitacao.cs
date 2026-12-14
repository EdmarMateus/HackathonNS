using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

/// <summary>
/// Chuva acumulada num período (dia ou pêntada), tal como a fonte a publicou. Imutável depois de gravada.
/// Única por fonte + versão + local + período (idempotência da ingestão).
/// </summary>
public class ObservacaoPrecipitacao : BaseEntity
{
    public Guid FonteDadosId { get; set; }
    public Guid VersaoId { get; set; }
    public Guid LocalObservacaoId { get; set; }
    public DateOnly Inicio { get; set; }
    public DateOnly Fim { get; set; }
    public Granularidade Granularidade { get; set; }
    /// <summary>Nulo quando o valor está em falta. Nunca se grava zero em vez de "em falta".</summary>
    public decimal? Milimetros { get; set; }
    public QualidadeObservacao Qualidade { get; set; }
    public DateTime IngeridaEm { get; set; }
    /// <summary>SHA-256 (hex) do ficheiro recebido pela API de onde veio (ver <see cref="FicheiroRecebido"/>).</summary>
    public string HashOrigem { get; set; } = string.Empty;
    /// <summary>SHA-256 (hex) do ficheiro bruto da fonte, declarado no contrato (campo hashBruto).</summary>
    public string HashBruto { get; set; } = string.Empty;
    /// <summary>
    /// Valor depois da calibração homologada da fonte nesta região. Nulo se não houver calibração.
    /// <see cref="Milimetros"/> (o original) nunca se altera.
    /// </summary>
    public decimal? MilimetrosCalibrados { get; set; }
    public Guid? CalibracaoId { get; set; }
    /// <summary>Lote de onde veio (onboarding de fonte). Reverter o lote apaga só as observações com este Id.</summary>
    public Guid? LoteImportacaoId { get; set; }
}
