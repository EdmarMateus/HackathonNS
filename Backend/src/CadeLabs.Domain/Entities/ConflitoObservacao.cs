using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

/// <summary>
/// Quarentena de um conflito entre pacotes (fecho dos dados, D3): a mesma fonte, local e período chegou com um valor diferente
/// do já gravado. Os dois valores ficam guardados; nada é apagado. O Gestor resolve (POST /qualidade/conflitos/{id}/resolver).
/// </summary>
public class ConflitoObservacao : BaseEntity
{
    public Guid FonteDadosId { get; set; }
    public Guid LocalObservacaoId { get; set; }
    public DateOnly Inicio { get; set; }
    public DateOnly Fim { get; set; }
    /// <summary>Observação já gravada (a que conta enquanto o conflito está pendente).</summary>
    public Guid ObservacaoId { get; set; }
    public decimal? MilimetrosGravado { get; set; }
    public decimal? MilimetrosNovo { get; set; }
    public string VersaoNova { get; set; } = string.Empty;
    /// <summary>SHA-256 do ficheiro de onde veio o valor novo.</summary>
    public string HashOrigemNovo { get; set; } = string.Empty;
    public string? LinhaOrigemNovo { get; set; }
    public Guid? LoteImportacaoId { get; set; }
    public EstadoConflitoObservacao Estado { get; set; } = EstadoConflitoObservacao.Pendente;
    public string? MotivoResolucao { get; set; }
    public string? ResolvidoPor { get; set; }
    public DateTime? ResolvidoEm { get; set; }
}
