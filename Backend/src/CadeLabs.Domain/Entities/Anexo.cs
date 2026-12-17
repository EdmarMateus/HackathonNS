using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

/// <summary>
/// Evidência de uma missão ou anexo de um caso (B3). Os bytes ficam na base (bytea) em tabela própria; o tipo é o detectado pelos bytes
/// iniciais (JPG, PNG ou WebP), nunca o declarado. O sha256 deduplica dentro do mesmo dono.
/// </summary>
public class Anexo : BaseEntity
{
    public DonoAnexo Dono { get; set; }
    public Guid DonoId { get; set; }
    public string NomeFicheiro { get; set; } = string.Empty;
    public string TipoConteudo { get; set; } = string.Empty;
    public long Tamanho { get; set; }
    public string Sha256 { get; set; } = string.Empty;
    public byte[] Conteudo { get; set; } = [];
    public string? Legenda { get; set; }
    public DateTime? CapturadoEm { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string CarregadoPor { get; set; } = string.Empty;
    public string? CarregadoPorSub { get; set; }
}
