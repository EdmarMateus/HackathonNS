using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class PropostaRepository(AppDbContext context) : IPropostaRepository
{
    public Task<Proposta?> GetByIdAsync(Guid id, CancellationToken ct) => context.Propostas.FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<IReadOnlyList<Proposta>> ListAsync(Guid? agricultorId, CancellationToken ct)
    {
        var q = context.Propostas.AsNoTracking();
        if (agricultorId is not null)
            q = from p in q
                join pa in context.Parcelas on p.ParcelaId equals pa.Id
                join f in context.Fazendas on pa.FazendaId equals f.Id
                where f.AgricultorId == agricultorId
                select p;
        return await q.OrderByDescending(p => p.CreatedAt).ToListAsync(ct);
    }

    public async Task AddAsync(Proposta proposta, CancellationToken ct) => await context.Propostas.AddAsync(proposta, ct);
    public async Task AddAceitacaoAsync(AceitacaoCondicoes aceitacao, CancellationToken ct) => await context.AceitacoesCondicoes.AddAsync(aceitacao, ct);
    public Task<AceitacaoCondicoes?> GetAceitacaoAsync(Guid propostaId, CancellationToken ct) =>
        context.AceitacoesCondicoes.FirstOrDefaultAsync(a => a.PropostaId == propostaId, ct);
    public Task<PagamentoPremio?> GetPagamentoAsync(Guid id, CancellationToken ct) => context.PagamentosPremio.FirstOrDefaultAsync(p => p.Id == id, ct);
    public Task<PagamentoPremio?> GetPagamentoActivoAsync(Guid propostaId, CancellationToken ct) =>
        context.PagamentosPremio.Where(p => p.PropostaId == propostaId && p.Estado != EstadoPagamentoPremio.Falhado)
            .OrderByDescending(p => p.PedidoEm).FirstOrDefaultAsync(ct);
    public async Task AddPagamentoAsync(PagamentoPremio pagamento, CancellationToken ct) => await context.PagamentosPremio.AddAsync(pagamento, ct);

    public async Task<bool> ExisteApoliceSobrepostaAsync(Guid parcelaId, string campanha, Cultura cultura, CancellationToken ct)
    {
        var datas = await context.Apolices.AsNoTracking()
            .Where(a => !a.Numero.StartsWith(Domain.Regras.MarcaDemo.Apolice) && a.ParcelaId == parcelaId && (a.Cultura == null || a.Cultura == cultura)
                        && a.Estado != EstadoApolice.Recusada && a.Estado != EstadoApolice.Encerrada && a.Estado != EstadoApolice.Arquivada)
            .Select(a => a.DataSementeira).ToListAsync(ct);
        return datas.Any(d => Domain.Regras.Campanha.De(d) == campanha);
    }

    public Task<Apolice?> GetApoliceByPropostaAsync(Guid propostaId, CancellationToken ct) =>
        context.Apolices.FirstOrDefaultAsync(a => a.PropostaId == propostaId, ct);

    public async Task<int> UltimoNumeroSequencialAsync(int ano, CancellationToken ct)
    {
        // O maior número, e não a contagem: apagar dados de demonstração não pode fazer repetir um número.
        var prefixo = $"NS-{ano}-";
        var ultimo = await context.Apolices.Where(a => a.PropostaId != null && a.Numero.StartsWith(prefixo)).MaxAsync(a => (string?)a.Numero, ct);
        return ultimo is null ? 0 : int.Parse(ultimo[prefixo.Length..], System.Globalization.CultureInfo.InvariantCulture);
    }

    public async Task AddApoliceAsync(Apolice apolice, CancellationToken ct) => await context.Apolices.AddAsync(apolice, ct);
}
