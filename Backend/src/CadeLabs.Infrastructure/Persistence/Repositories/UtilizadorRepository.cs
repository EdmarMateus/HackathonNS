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

    public async Task<(IReadOnlyList<Utilizador> Itens, int Total)> ListAsync(PerfilUtilizador? perfil, EstadoUtilizador? estado,
        string? pesquisa, int saltar, int tamanho, CancellationToken ct)
    {
        var q = context.Utilizadores.AsNoTracking().AsQueryable();
        if (perfil is { } p) q = q.Where(u => u.Perfil == p);
        if (estado is { } e) q = q.Where(u => u.Estado == e);
        if (!string.IsNullOrWhiteSpace(pesquisa))
        {
            var termo = pesquisa.Trim().ToLower();
            q = q.Where(u => u.Email.Contains(termo) || u.NomeCompleto.ToLower().Contains(termo));
        }
        var total = await q.CountAsync(ct);
        var itens = await q.OrderByDescending(u => u.CreatedAt).ThenBy(u => u.Id).Skip(saltar).Take(tamanho).ToListAsync(ct);
        return (itens, total);
    }
}
