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

    // Fecho dos dados (D3, D4): estado de qualidade e origem do valor. O valor original nunca muda.
    /// <summary>Válida por omissão; as regras QUALIDADE_* podem marcá-la Suspeita ou Rejeitada (com motivo).</summary>
    public EstadoQualidadeObservacao EstadoQualidade { get; set; } = EstadoQualidadeObservacao.Valida;
    public string? MotivoQualidade { get; set; }
    /// <summary>Texto da célula tal como veio no ficheiro (antes de converter para mm). Nulo nos dados antigos.</summary>
    public string? ValorBruto { get; set; }
    /// <summary>Unidade declarada no mapeamento (ex.: "mm", "polegadas"). Nula nos dados antigos.</summary>
    public string? UnidadeOriginal { get; set; }
    /// <summary>Código de falta encontrado (ex.: "-999", "NA", vazio). Nulo quando havia valor.</summary>
    public string? CodigoFalta { get; set; }
    /// <summary>Onde estava no ficheiro (ex.: "linha 12").</summary>
    public string? LinhaOrigem { get; set; }
    /// <summary>"real" (omissão), "simulada" ou "manual". As simuladas nunca decidem pagamentos (fecho D6).</summary>
    public string OrigemDados { get; set; } = OrigensObservacao.Real;
}

/// <summary>Valores de <see cref="ObservacaoPrecipitacao.OrigemDados"/>.</summary>
public static class OrigensObservacao
{
    public const string Real = "real";
    public const string Simulada = "simulada";
    public const string Manual = "manual";

    public static string Normalizar(string? texto) => texto?.Trim().ToLowerInvariant() switch
    {
        Simulada => Simulada,
        Manual => Manual,
        _ => Real
    };
}
