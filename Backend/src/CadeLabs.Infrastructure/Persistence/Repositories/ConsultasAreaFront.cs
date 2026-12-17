using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

/// <summary>Leituras paginadas no servidor para o front (listas do N08, eventos e pagamentos da apólice do agricultor).</summary>
public class ConsultasAreaFront(AppDbContext db) : IConsultasAreaFront
{
    public async Task<(IReadOnlyList<TrabalhoSegundoPlano> Itens, int Total)> TrabalhosAsync(TipoTrabalho tipo, int pagina, int tamanho,
        CancellationToken ct)
    {
        var q = db.Trabalhos.AsNoTracking().Where(t => t.Tipo == tipo);
        var total = await q.CountAsync(ct);
        var itens = await q.OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.Id).Skip((pagina - 1) * tamanho).Take(tamanho).ToListAsync(ct);
        return (itens, total);
    }

    public async Task<(IReadOnlyList<LinhaFicheiroRecebido> Itens, int Total)> FicheirosAsync(int pagina, int tamanho, CancellationToken ct)
    {
        var q = db.FicheirosRecebidos.AsNoTracking();
        var total = await q.CountAsync(ct);
        var itens = await q.OrderByDescending(f => f.RecebidoEm).ThenBy(f => f.Hash).Skip((pagina - 1) * tamanho).Take(tamanho)
            .Select(f => new LinhaFicheiroRecebido(f.Hash, f.Nome, f.Contrato, f.RecebidoEm, f.RecebidoPor, f.TamanhoBytes, f.UsoPermitido))
            .ToListAsync(ct);
        return (itens, total);
    }

    public async Task<(IReadOnlyList<EventoSinistro> Itens, int Total)> EventosDaApoliceAsync(Guid apoliceId, int pagina, int tamanho,
        CancellationToken ct)
    {
        var q = db.EventosSinistro.AsNoTracking().Where(e => e.ApoliceId == apoliceId);
        var total = await q.CountAsync(ct);
        var itens = await q.OrderByDescending(e => e.JanelaFim).ThenByDescending(e => e.CreatedAt).Skip((pagina - 1) * tamanho).Take(tamanho)
            .ToListAsync(ct);
        return (itens, total);
    }

    public async Task<IReadOnlyDictionary<Guid, PagamentoIndemnizacao>> PagamentosPorEventoAsync(IReadOnlyCollection<Guid> eventoIds,
        CancellationToken ct)
    {
        if (eventoIds.Count == 0) return new Dictionary<Guid, PagamentoIndemnizacao>();
        var lista = await db.PagamentosIndemnizacao.AsNoTracking().Where(p => eventoIds.Contains(p.EventoSinistroId)).ToListAsync(ct);
        return lista.GroupBy(p => p.EventoSinistroId).ToDictionary(g => g.Key, g => g.OrderByDescending(p => p.CreatedAt).First());
    }

    public async Task<(IReadOnlyList<(PagamentoIndemnizacao Pagamento, string? EventoReferencia)> Itens, int Total)> PagamentosDaApoliceAsync(
        Guid apoliceId, int pagina, int tamanho, CancellationToken ct)
    {
        var q = db.PagamentosIndemnizacao.AsNoTracking().Where(p => p.ApoliceId == apoliceId);
        var total = await q.CountAsync(ct);
        var linhas = await (from p in q
                            join e in db.EventosSinistro.AsNoTracking() on p.EventoSinistroId equals e.Id into ev
                            from e in ev.DefaultIfEmpty()
                            orderby p.CreatedAt descending
                            select new { p, Ref = e == null ? null : e.Referencia })
            .Skip((pagina - 1) * tamanho).Take(tamanho).ToListAsync(ct);
        return (linhas.Select(l => (l.p, l.Ref)).ToList(), total);
    }
}
