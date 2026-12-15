using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

/// <summary>
/// Sessão renovável. O refresh token nunca é guardado: só o hash SHA-256 (HashRefresh). Cada renovação cria uma sessão
/// nova na mesma família e revoga a anterior (Rodada). CreatedAt (BaseEntity) é a data de criação.
/// </summary>
public class SessaoUtilizador : BaseEntity
{
    public Guid UtilizadorId { get; set; }
    public Guid FamiliaId { get; set; }
    public string HashRefresh { get; set; } = string.Empty;
    public DateTime ExpiraEm { get; set; }
    public DateTime? RevogadoEm { get; set; }
    public MotivoRevogacaoSessao? MotivoRevogacao { get; set; }
    public string? Ip { get; set; }
    public string? UserAgent { get; set; }
}
