using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class ApoliceRepository(AppDbContext context) : IApoliceRepository
{
    public Task<Apolice?> GetByIdAsync(Guid id, CancellationToken ct) =>
        context.Apolices.FirstOrDefaultAsync(a => a.Id == id, ct);

    public async Task<IReadOnlyList<Apolice>> ListAsync(Guid? agricultorId, CancellationToken ct)
    {
        var query = context.Apolices.AsNoTracking();
        if (agricultorId is not null)
            query = from a in query
                    join p in context.Parcelas on a.ParcelaId equals p.Id
                    join f in context.Fazendas on p.FazendaId equals f.Id
                    where f.AgricultorId == agricultorId
                    select a;
        return await query.OrderByDescending(a => a.DataAdesao).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Apolice>> ListActivasByEstacaoAsync(Guid estacaoId, CancellationToken ct) =>
        await context.Apolices
            .Where(a => a.EstacaoId == estacaoId && a.Estado == EstadoApolice.Activa)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Apolice>> ListActivasByProvinciaAsync(Provincia provincia, CancellationToken ct) =>
        await (from a in context.Apolices
               join p in context.Parcelas on a.ParcelaId equals p.Id
               join f in context.Fazendas on p.FazendaId equals f.Id
               where a.Estado == EstadoApolice.Activa && f.Localizacao.Provincia == provincia
               select a).ToListAsync(ct);

    public async Task<IReadOnlyDictionary<EstadoApolice, int>> CountByEstadoAsync(CancellationToken ct) =>
        await context.Apolices.GroupBy(a => a.Estado)
            .Select(g => new { g.Key, Total = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Total, ct);

    public async Task<IReadOnlyList<(Apolice Apolice, string Agricultor)>> ListAvaliaveisByProdutosAsync(
        IReadOnlyCollection<Guid> produtoIds, CancellationToken ct)
    {
        var ids = produtoIds.ToArray();
        var linhas = await (from a in context.Apolices.AsNoTracking()
                            join p in context.Parcelas on a.ParcelaId equals p.Id
                            join f in context.Fazendas on p.FazendaId equals f.Id
                            join ag in context.Agricultores on f.AgricultorId equals ag.Id
                            where a.ProdutoId != null && ids.Contains(a.ProdutoId.Value)
                                  && (a.Estado == EstadoApolice.Activa || a.Estado == EstadoApolice.Encerrada)
                            orderby a.DataSementeira descending
                            select new { a, ag.Nome }).ToListAsync(ct);
        return linhas.Select(x => (x.a, x.Nome)).ToList();
    }

    public Task<Guid?> GetAgricultorIdAsync(Guid apoliceId, CancellationToken ct) =>
        (from a in context.Apolices
         join p in context.Parcelas on a.ParcelaId equals p.Id
         join f in context.Fazendas on p.FazendaId equals f.Id
         where a.Id == apoliceId
         select (Guid?)f.AgricultorId).FirstOrDefaultAsync(ct);

    public async Task AddAsync(Apolice apolice, CancellationToken ct) =>
        await context.Apolices.AddAsync(apolice, ct);
}
