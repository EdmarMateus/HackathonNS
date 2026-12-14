using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

/// <summary>
/// Um ficheiro entregue por uma fonte, tal como chegou. O original fica imutável (ArmazenamentoRef, identificado pelo hash);
/// o lote guarda o mapeamento com que foi lido e o último relatório. Único por fonte + hash (receber duas vezes é o mesmo lote).
/// </summary>
public class LoteImportacao : BaseEntity
{
    public Guid FonteDadosId { get; set; }
    public string NomeFicheiro { get; set; } = string.Empty;
    public string HashSha256 { get; set; } = string.Empty;
    public long TamanhoBytes { get; set; }
    public DateTime RecebidoEm { get; set; }
    /// <summary>Quem entregou ou carregou (texto livre até ao P13).</summary>
    public string RecebidoPor { get; set; } = string.Empty;
    /// <summary>Versão do mapeamento usada na última inspecção, validação ou aceitação.</summary>
    public Guid? MapeamentoId { get; set; }
    public EstadoLote Estado { get; set; } = EstadoLote.Recebido;
    /// <summary>Último relatório (inspecção ou validação), em JSON, com contagens e exemplos.</summary>
    public string? RelatorioJson { get; set; }
    /// <summary>Onde está o original: "ficheiros_recebidos/{hash}".</summary>
    public string ArmazenamentoRef { get; set; } = string.Empty;
}
