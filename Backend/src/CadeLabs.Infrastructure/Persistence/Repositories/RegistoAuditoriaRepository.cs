using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class RegistoAuditoriaRepository(AppDbContext context) : IRegistoAuditoriaRepository
{
    public async Task AddAsync(RegistoAuditoria registo, CancellationToken ct) =>
        await context.RegistosAuditoria.AddAsync(registo, ct);

    public async Task<IReadOnlyList<RegistoAuditoria>> ListAsync(string? entidade, string? actor, int limite, CancellationToken ct)
    {
        var q = context.RegistosAuditoria.AsNoTracking();
        if (entidade is not null)
            q = q.Where(r => r.Entidade == entidade);
        if (actor is not null)
        {
            var padrao = $"%{actor.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            q = q.Where(r => EF.Functions.ILike(r.Actor, padrao));
        }
        return await q.OrderByDescending(r => r.Em).Take(limite).ToListAsync(ct);
    }
}
