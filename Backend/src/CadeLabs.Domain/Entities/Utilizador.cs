using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

/// <summary>
/// Conta de acesso. CreatedAt (BaseEntity) é a data de criação. Email guardado normalizado (minúsculas, sem espaços).
/// PasswordHash no formato "pbkdf2$iterações$sal$hash" (ver HashPalavraPasse); nunca a palavra-passe.
/// </summary>
public class Utilizador : BaseEntity
{
    public string Email { get; set; } = string.Empty;
    public string NomeCompleto { get; set; } = string.Empty;
    public PerfilUtilizador Perfil { get; set; }
    /// <summary>Obrigatório para o perfil Cliente; null para os outros.</summary>
    public Guid? AgricultorId { get; set; }
    public EstadoUtilizador Estado { get; set; } = EstadoUtilizador.Activo;
    public string PasswordHash { get; set; } = string.Empty;
    public DateTime? UltimoLoginEm { get; set; }
    public int TentativasFalhadas { get; set; }
    public DateTime? BloqueadoAte { get; set; }
}
