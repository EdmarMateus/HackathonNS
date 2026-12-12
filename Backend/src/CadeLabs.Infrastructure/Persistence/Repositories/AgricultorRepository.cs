using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class AgricultorRepository(AppDbContext context) : IAgricultorRepository
{
    public Task<Agricultor?> GetByIdAsync(Guid id, CancellationToken ct) =>
        context.Agricultores.FirstOrDefaultAsync(a => a.Id == id, ct);

    public async Task<IReadOnlyList<Agricultor>> ListAsync(CancellationToken ct) =>
        await context.Agricultores.AsNoTracking().OrderBy(a => a.Nome).ToListAsync(ct);

    public Task<Agricultor?> GetByEmailAsync(string email, CancellationToken ct) =>
        context.Agricultores.FirstOrDefaultAsync(a => a.Email == email, ct);

    public Task<bool> ExistsByEmailAsync(string email, CancellationToken ct) =>
        context.Agricultores.AnyAsync(a => a.Email == email, ct);

    public Task<bool> ExistsByNifAsync(string nif, CancellationToken ct) =>
        context.Agricultores.AnyAsync(a => a.Nif == nif, ct);

    public async Task AddAsync(Agricultor agricultor, CancellationToken ct) =>
        await context.Agricultores.AddAsync(agricultor, ct);
}