using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class IndicadoresRepository(AppDbContext context) : IIndicadoresRepository
{
    public async Task<DadosIndicadores> CarregarAsync(Provincia? provincia, DateOnly janelaDe, DateOnly janelaAte, DateTime alertasDesde, CancellationToken ct)
    {
        var apolicesQ = from a in context.Apolices.AsNoTracking()
                        join p in context.Parcelas on a.ParcelaId equals p.Id
                        join f in context.Fazendas on p.FazendaId equals f.Id
                        where !a.Numero.StartsWith(Domain.Regras.MarcaDemo.Apolice)
                              && !context.Agricultores.Any(g => g.Id == f.AgricultorId && g.Nome.StartsWith(Domain.Regras.MarcaDemo.AgricultorCaso))
                              && (provincia == null || f.Localizacao.Provincia == provincia)
                        select new { a, f.AgricultorId, FazendaId = f.Id, ParcelaId = p.Id, f.Localizacao.Provincia };
        var apolices = (await apolicesQ.ToListAsync(ct))
            .Select(x => new ApoliceIndicador(x.a.Id, x.AgricultorId, x.FazendaId, x.ParcelaId, x.Provincia, x.a.Estado,
                x.a.Capital, x.a.PremioTotal, x.a.DataActivacao != null))
            .ToList();

        var indemnizacoes = await (from i in context.Indemnizacoes.AsNoTracking()
                                   join a in context.Apolices on i.ApoliceId equals a.Id
                                   join p in context.Parcelas on a.ParcelaId equals p.Id
                                   join f in context.Fazendas on p.FazendaId equals f.Id
                                   where provincia == null || f.Localizacao.Provincia == provincia
                                   select new IndemnizacaoIndicador(i.ApoliceId, f.Localizacao.Provincia, i.Estado, i.ValorCalculado))
            .ToListAsync(ct);

        var estacoes = await context.EstacoesMeteorologicas.AsNoTracking()
            .Where(e => provincia == null || e.Provincia == provincia)
            .OrderBy(e => e.Nome)
            .Select(e => new EstacaoIndicador(
                e.Id, e.Nome, e.Provincia,
                context.ObservacoesChuva.Where(o => o.EstacaoId == e.Id).Max(o => (DateOnly?)o.Data),
                context.ObservacoesChuva.Where(o => o.EstacaoId == e.Id && o.Data >= janelaDe && o.Data <= janelaAte)
                    .Select(o => o.Data).Distinct().Count()))
            .ToListAsync(ct);

        var alertas = await context.EventosRecebidos.AsNoTracking()
            .CountAsync(e => e.Fonte == OrigemDados.Ggpen && e.Tipo == TipoEvento.AlertaSeca && e.RecebidoEm >= alertasDesde
                             && (provincia == null || e.Provincia == provincia), ct);

        var casosQ = context.Casos.AsNoTracking().Where(c => c.Estado != EstadoCaso.Concluido);
        if (provincia is not null)
            casosQ = casosQ.Where(c => context.Fazendas.Any(f => f.AgricultorId == c.AgricultorId && f.Localizacao.Provincia == provincia));
        var casos = await casosQ.GroupBy(c => c.Tipo).Select(g => new { g.Key, Total = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Total, ct);

        return new DadosIndicadores(apolices, indemnizacoes, estacoes, alertas, casos);
    }
}
