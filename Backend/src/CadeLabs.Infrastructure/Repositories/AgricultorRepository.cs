using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Entities;
using CadeLabs.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Repositories;

public sealed class AgricultorRepository(AppDbContext db) : IAgricultorRepository
{
    public async Task AdicionarAsync(Agricultor agricultor, CancellationToken cancellationToken)
    {
        db.Set<Agricultor>().Add(agricultor);
        await db.SaveChangesAsync(cancellationToken);
    }

    public Task<Agricultor?> ObterAsync(Guid id, CancellationToken cancellationToken) =>
        db.Set<Agricultor>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Agricultor>> ListarAsync(int deslocamento, int limite, CancellationToken cancellationToken) =>
        await db.Set<Agricultor>().AsNoTracking().OrderBy(x => x.CriadoEm).ThenBy(x => x.Id)
            .Skip(deslocamento).Take(limite).ToArrayAsync(cancellationToken);

    public async Task<Agricultor?> ActualizarAsync(Guid id, string nome, string telefone, string? email, CancellationToken cancellationToken)
    {
        var agricultor = await db.Set<Agricultor>().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (agricultor is null) return null;
        agricultor.Actualizar(nome, telefone, email);
        await db.SaveChangesAsync(cancellationToken);
        return agricultor;
    }

    public async Task<bool> ExcluirAsync(Guid id, CancellationToken cancellationToken) =>
        await db.Set<Agricultor>().Where(x => x.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;
}
