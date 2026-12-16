using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class ProdutoSeguroRepository(AppDbContext context) : IProdutoSeguroRepository
{
    public async Task<IReadOnlyList<ProdutoSeguro>> ListAsync(CancellationToken ct) =>
        await context.ProdutosSeguro.AsNoTracking()
            .Include(p => p.Fases.OrderBy(f => f.DiaInicio))
            .OrderBy(p => p.Nome)
            .ToListAsync(ct);

    public Task<ProdutoSeguro?> GetByIdAsync(Guid id, CancellationToken ct) =>
        context.ProdutosSeguro.AsNoTracking()
            .Include(p => p.Fases.OrderBy(f => f.DiaInicio))
            .FirstOrDefaultAsync(p => p.Id == id, ct);

    public Task<ProdutoSeguro?> GetForUpdateAsync(Guid id, CancellationToken ct) =>
        context.ProdutosSeguro.FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<IReadOnlyList<ProdutoSeguro>> ListVersoesAsync(Guid raizId, CancellationToken ct) =>
        await context.ProdutosSeguro.AsNoTracking()
            .Include(p => p.Fases.OrderBy(f => f.DiaInicio))
            .Where(p => p.Id == raizId || p.ProdutoRaizId == raizId)
            .OrderByDescending(p => p.Versao)
            .ToListAsync(ct);

    public async Task<IReadOnlyDictionary<Guid, int>> CountApolicesActivasAsync(CancellationToken ct) =>
        await context.Apolices.AsNoTracking()
            .Where(a => a.Estado == EstadoApolice.Activa && a.ProdutoId != null)
            .GroupBy(a => a.ProdutoId!.Value)
            .Select(g => new { g.Key, Total = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Total, ct);

    public async Task AddAsync(ProdutoSeguro produto, CancellationToken ct) =>
        await context.ProdutosSeguro.AddAsync(produto, ct);

    public Task<ProdutoSeguro?> GetActiveByCulturaAsync(Cultura cultura, CancellationToken ct) =>
        context.ProdutosSeguro.AsNoTracking()
            .Include(p => p.Fases.OrderBy(f => f.DiaInicio))
            .Where(p => p.Cultura == cultura && p.Activo && p.Risco == RiscoCoberto.Seca)
            .OrderBy(p => p.RegiaoCodigo).ThenBy(p => p.Nome) // "" (nacional) primeiro
            .FirstOrDefaultAsync(ct);

    public async Task<ProdutoSeguro?> GetActiveByCulturaRegiaoAsync(Cultura cultura, string? regiaoCodigo, CancellationToken ct)
    {
        var regiao = regiaoCodigo ?? string.Empty;
        var candidatos = await context.ProdutosSeguro.AsNoTracking()
            .Include(p => p.Fases.OrderBy(f => f.DiaInicio))
            .Where(p => p.Cultura == cultura && p.Activo && p.Risco == RiscoCoberto.Seca && (p.RegiaoCodigo == regiao || p.RegiaoCodigo == ""))
            .ToListAsync(ct);
        return candidatos.OrderByDescending(p => p.RegiaoCodigo == regiao && regiao != "").ThenBy(p => p.Nome).FirstOrDefault();
    }
}
