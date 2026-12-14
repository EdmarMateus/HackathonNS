using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class UtilizadorRepository(AppDbContext context) : IUtilizadorRepository
{
    public Task<Utilizador?> GetByIdAsync(Guid id, CancellationToken ct) =>
        context.Utilizadores.FirstOrDefaultAsync(u => u.Id == id, ct);

    public Task<Utilizador?> GetByEmailAsync(string email, CancellationToken ct) =>
        context.Utilizadores.FirstOrDefaultAsync(u => u.Email == email, ct);

    public Task<bool> ExisteParaAgricultorAsync(Guid agricultorId, CancellationToken ct) =>
        context.Utilizadores.AnyAsync(u => u.AgricultorId == agricultorId, ct);

    public Task<bool> ExistePerfilAsync(PerfilUtilizador perfil, CancellationToken ct) =>
        context.Utilizadores.AnyAsync(u => u.Perfil == perfil, ct);

    public async Task AddAsync(Utilizador utilizador, CancellationToken ct) => await context.Utilizadores.AddAsync(utilizador, ct);
}
