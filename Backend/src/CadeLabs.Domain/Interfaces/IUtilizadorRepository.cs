using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Interfaces;

public interface IUtilizadorRepository
{
    Task<Utilizador?> GetByIdAsync(Guid id, CancellationToken ct);
    /// <summary>Recebe o email já normalizado.</summary>
    Task<Utilizador?> GetByEmailAsync(string email, CancellationToken ct);
    Task<bool> ExisteParaAgricultorAsync(Guid agricultorId, CancellationToken ct);
    Task<bool> ExistePerfilAsync(PerfilUtilizador perfil, CancellationToken ct);
    Task AddAsync(Utilizador utilizador, CancellationToken ct);
}
