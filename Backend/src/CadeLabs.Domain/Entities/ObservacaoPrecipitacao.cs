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
    /// <summary>SHA-256 (hex) do ficheiro bruto de onde veio (ver <see cref="FicheiroRecebido"/>).</summary>
    public string HashOrigem { get; set; } = string.Empty;
}
