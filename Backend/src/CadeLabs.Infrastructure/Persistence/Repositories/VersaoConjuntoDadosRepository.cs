using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class VersaoConjuntoDadosRepository(AppDbContext context) : IVersaoConjuntoDadosRepository
{
    public Task<VersaoConjuntoDados?> GetAsync(Guid fonteDadosId, string versao, CancellationToken ct) =>
        context.VersoesConjuntoDados.AsNoTracking().FirstOrDefaultAsync(v => v.FonteDadosId == fonteDadosId && v.Versao == versao, ct);

    public async Task<IReadOnlyList<VersaoConjuntoDados>> ListByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct) =>
        await context.VersoesConjuntoDados.AsNoTracking().Where(v => ids.Contains(v.Id)).ToListAsync(ct);

    public async Task AddAsync(VersaoConjuntoDados versao, CancellationToken ct) =>
        await context.VersoesConjuntoDados.AddAsync(versao, ct);
}
