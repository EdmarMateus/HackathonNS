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
    /// <summary>Página ordenada por data de criação (mais recentes primeiro). Pesquisa no nome ou no email, sem distinguir maiúsculas.</summary>
    Task<(IReadOnlyList<Utilizador> Itens, int Total)> ListAsync(PerfilUtilizador? perfil, EstadoUtilizador? estado, string? pesquisa,
        int saltar, int tamanho, CancellationToken ct);
}
