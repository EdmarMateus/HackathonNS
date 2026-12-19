using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Regras;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

/// <summary>
/// Leituras dos painéis, listas e fila (A2–A8). Cada método é um número fixo de consultas, com agrupamentos, junções, contagens e
/// paginação no servidor. Pesquisa de texto com ToLower().Contains (traduz para lower(...) LIKE no PostgreSQL, com parâmetros).
/// </summary>
public class ConsultasPaineis(AppDbContext db) : IConsultasPaineis
{
    private static readonly EstadoApolice[] Emitidas = [EstadoApolice.AguardaPagamento, EstadoApolice.Activa, EstadoApolice.Encerrada];
    private static readonly EstadoApolice[] ComPremio = [EstadoApolice.Activa, EstadoApolice.Encerrada];
    private static readonly EstadoCaso[] CasosPendentes = [EstadoCaso.Aberto, EstadoCaso.EmAnalise, EstadoCaso.AguardaInformacao];

    private sealed class ApoliceFiltrada
    {
        public Apolice Ap { get; init; } = null!;
        public Provincia Provincia { get; init; }
        public Cultura Cultura { get; init; }
        public string? Campanha { get; init; }
        public Guid AgricultorId { get; init; }
    }

    private IQueryable<ApoliceFiltrada> Apolices(FiltroPainel f)
    {
        var q = from ap in db.Apolices
                join p in db.Parcelas on ap.ParcelaId equals p.Id
                join fz in db.Fazendas on p.FazendaId equals fz.Id
                join pr in db.Propostas on ap.PropostaId equals (Guid?)pr.Id into prs
                from pr in prs.DefaultIfEmpty()
                join prod in db.ProdutosSeguro on ap.ProdutoId equals (Guid?)prod.Id into prods
                from prod in prods.DefaultIfEmpty()
                select new ApoliceFiltrada
                {
                    Ap = ap, Provincia = fz.Localizacao.Provincia, Cultura = ap.Cultura ?? p.Cultura,
                    Campanha = pr != null ? pr.Campanha : prod != null ? prod.Campanha : null, AgricultorId = fz.AgricultorId
                };
        if (f.Provincia is { } prov) q = q.Where(x => x.Provincia == prov);
        if (f.Cultura is { } cult) q = q.Where(x => x.Cultura == cult);
        if (!string.IsNullOrWhiteSpace(f.Campanha)) q = q.Where(x => x.Campanha == f.Campanha);
        return q;
    }

    private IQueryable<Fazenda> Fazendas(FiltroPainel f)
    {
        var q = db.Fazendas.AsQueryable();
        if (f.Provincia is { } prov) q = q.Where(x => x.Localizacao.Provincia == prov);
        if (f.Cultura is { } cult) q = q.Where(x => db.Parcelas.Any(p => p.FazendaId == x.Id && p.Cultura == cult));
        return q;
    }

    private IQueryable<Agricultor> Agricultores(FiltroPainel f)
    {
        var q = db.Agricultores.AsQueryable();
        if (f.Provincia is not null || f.Cultura is not null)
        {
            var fazendas = Fazendas(f);
            q = q.Where(a => fazendas.Any(fz => fz.AgricultorId == a.Id));
        }
        return q;
    }

    private IQueryable<PagamentoIndemnizacao> PagamentosFiltrados(FiltroPainel f)
    {
        var apolices = Apolices(f);
        return db.PagamentosIndemnizacao.Where(pg => apolices.Any(a => a.Ap.Id == pg.ApoliceId));
    }

    public async Task<AgregadosPainel> ResumoAsync(FiltroPainel f, DateTime agoraUtc, CancellationToken ct)
    {
        var limite30 = agoraUtc.AddDays(-30);
        var agricultores = Agricultores(f);
        var fazendas = Fazendas(f);
        var apolices = Apolices(f);
        var porEstado = await apolices.GroupBy(a => a.Ap.Estado)
            .Select(g => new { g.Key, Total = g.Count(), Premio = g.Sum(x => x.Ap.PremioTotal) }).ToListAsync(ct);
        var pagos = await PagamentosFiltrados(f).Where(p => p.Estado == EstadoPagamentoIndemnizacao.Recebida)
            .GroupBy(_ => 1).Select(g => new { Total = g.Sum(p => p.Valor), N = g.Count() }).FirstOrDefaultAsync(ct);
        var casos = db.Casos.Where(c => CasosPendentes.Contains(c.Estado));
        if (f.Provincia is not null || f.Cultura is not null)
        {
            var ags = agricultores;
            casos = casos.Where(c => ags.Any(a => a.Id == c.AgricultorId));
        }
        var pedidos = await casos.GroupBy(_ => 1)
            .Select(g => new { N = g.Count(), Alta = g.Count(c => c.Prioridade == PrioridadeCaso.Alta) }).FirstOrDefaultAsync(ct);

        return new AgregadosPainel(
            await agricultores.CountAsync(ct),
            await agricultores.CountAsync(a => a.CreatedAt < limite30, ct),
            await fazendas.CountAsync(ct),
            await fazendas.Select(x => x.Localizacao.Provincia).Distinct().CountAsync(ct),
            porEstado.Where(x => x.Key == EstadoApolice.Activa).Sum(x => x.Total),
            porEstado.Sum(x => x.Total),
            porEstado.Where(x => Emitidas.Contains(x.Key)).Sum(x => x.Premio),
            porEstado.Where(x => ComPremio.Contains(x.Key)).Sum(x => x.Premio),
            pagos?.Total ?? 0m, pagos?.N ?? 0, pedidos?.N ?? 0, pedidos?.Alta ?? 0);
    }

    public async Task<(IReadOnlyList<PontoMensal> Emitidos, IReadOnlyList<PontoMensal> Recebidos)> EvolucaoAsync(FiltroPainel f, DateTime desdeUtc,
        CancellationToken ct)
    {
        var apolices = Apolices(f);
        var emitidos = await apolices.Where(a => Emitidas.Contains(a.Ap.Estado) && a.Ap.DataAdesao >= desdeUtc)
            .GroupBy(a => new { a.Ap.DataAdesao.Year, a.Ap.DataAdesao.Month })
            .Select(g => new PontoMensal(g.Key.Year, g.Key.Month, g.Sum(x => x.Ap.PremioTotal))).ToListAsync(ct);
        var recebidos = await apolices.Where(a => ComPremio.Contains(a.Ap.Estado) && a.Ap.DataActivacao != null && a.Ap.DataActivacao >= desdeUtc)
            .GroupBy(a => new { a.Ap.DataActivacao!.Value.Year, a.Ap.DataActivacao!.Value.Month })
            .Select(g => new PontoMensal(g.Key.Year, g.Key.Month, g.Sum(x => x.Ap.PremioTotal))).ToListAsync(ct);
        return (emitidos, recebidos);
    }

    public async Task<IReadOnlyList<AgregadoProvincia>> PorProvinciaAsync(FiltroPainel f, CancellationToken ct)
    {
        var fz = await Fazendas(f).GroupBy(x => x.Localizacao.Provincia)
            .Select(g => new { g.Key, Fazendas = g.Count(), Area = g.Sum(x => x.AreaHectares), Agricultores = g.Select(x => x.AgricultorId).Distinct().Count() })
            .ToListAsync(ct);
        var ap = await Apolices(f).GroupBy(x => x.Provincia)
            .Select(g => new
            {
                g.Key,
                Activas = g.Count(x => x.Ap.Estado == EstadoApolice.Activa),
                Capital = g.Where(x => x.Ap.Estado == EstadoApolice.Activa).Sum(x => x.Ap.Capital),
                Premios = g.Where(x => Emitidas.Contains(x.Ap.Estado)).Sum(x => x.Ap.PremioTotal)
            }).ToListAsync(ct);
        var apolices = Apolices(f);
        var ind = await (from pg in db.PagamentosIndemnizacao
                         join a in apolices on pg.ApoliceId equals a.Ap.Id
                         where pg.Estado == EstadoPagamentoIndemnizacao.Recebida
                         group pg by a.Provincia into g
                         select new { g.Key, Total = g.Sum(x => x.Valor) }).ToListAsync(ct);
        return CatalogoProvincias.Suportadas.Select(p =>
        {
            var a = fz.FirstOrDefault(x => x.Key == p);
            var b = ap.FirstOrDefault(x => x.Key == p);
            return new AgregadoProvincia(p, a?.Agricultores ?? 0, a?.Fazendas ?? 0, a?.Area ?? 0m, b?.Activas ?? 0, b?.Capital ?? 0m,
                b?.Premios ?? 0m, ind.FirstOrDefault(x => x.Key == p)?.Total ?? 0m);
        }).ToList();
    }

    public async Task<IReadOnlyList<AgregadoCultura>> PorCulturaAsync(FiltroPainel f, CancellationToken ct)
    {
        var fazendas = Fazendas(f);
        var suportadas = CatalogoCulturas.Suportadas;
        var q = from p in db.Parcelas
                join fz in fazendas on p.FazendaId equals fz.Id
                where suportadas.Contains(p.Cultura)
                select new { p.Cultura, p.FazendaId };
        if (f.Cultura is { } c) q = q.Where(x => x.Cultura == c);
        return await q.GroupBy(x => x.Cultura).Select(g => new AgregadoCultura(g.Key, g.Select(x => x.FazendaId).Distinct().Count()))
            .ToListAsync(ct);
    }

    private static string? Termo(string? q) => string.IsNullOrWhiteSpace(q) ? null : q.Trim().ToLowerInvariant();

    private static (int Skip, int Take) Pagina(int pagina, int tamanho) => ((Math.Max(pagina, 1) - 1) * tamanho, tamanho);

    public async Task<(IReadOnlyList<LinhaAgricultor> Itens, int Total)> AgricultoresAsync(FiltroLista f, bool? estadoActivo, CancellationToken ct)
    {
        var q = db.Agricultores.AsQueryable();
        if (Termo(f.Q) is { } t)
            q = q.Where(a => a.Nome.ToLower().Contains(t) || a.Email.ToLower().Contains(t));
        if (f.Provincia is { } prov)
            q = q.Where(a => db.Fazendas.Any(fz => fz.AgricultorId == a.Id && fz.Localizacao.Provincia == prov));
        var activas = from ap in db.Apolices
                      join p in db.Parcelas on ap.ParcelaId equals p.Id
                      join fz in db.Fazendas on p.FazendaId equals fz.Id
                      where ap.Estado == EstadoApolice.Activa
                      select new { fz.AgricultorId, ap.Id };
        if (estadoActivo is { } e)
            q = e ? q.Where(a => activas.Any(x => x.AgricultorId == a.Id)) : q.Where(a => !activas.Any(x => x.AgricultorId == a.Id));
        var total = await q.CountAsync(ct);
        var (skip, take) = Pagina(f.Pagina, f.Tamanho);
        var linhas = await q.OrderBy(a => a.Nome).ThenBy(a => a.Id).Skip(skip).Take(take).Select(a => new
        {
            a.Id, a.Nome, a.Telefone, a.Email, a.CreatedAt, a.UpdatedAt,
            Provincia = db.Fazendas.Where(fz => fz.AgricultorId == a.Id).OrderBy(fz => fz.CreatedAt).Select(fz => (Provincia?)fz.Localizacao.Provincia).FirstOrDefault(),
            Municipio = db.Fazendas.Where(fz => fz.AgricultorId == a.Id).OrderBy(fz => fz.CreatedAt).Select(fz => fz.Localizacao.Municipio).FirstOrDefault(),
            Fazendas = db.Fazendas.Count(fz => fz.AgricultorId == a.Id),
            Area = db.Fazendas.Where(fz => fz.AgricultorId == a.Id).Sum(fz => (decimal?)fz.AreaHectares),
            Activas = activas.Count(x => x.AgricultorId == a.Id),
            UltimaApolice = (from ap in db.Apolices
                             join p in db.Parcelas on ap.ParcelaId equals p.Id
                             join fz in db.Fazendas on p.FazendaId equals fz.Id
                             where fz.AgricultorId == a.Id
                             select (DateTime?)(ap.UpdatedAt ?? ap.CreatedAt)).Max(),
            UltimoCaso = db.Casos.Where(c => c.AgricultorId == a.Id).Max(c => (DateTime?)(c.UpdatedAt ?? c.CreatedAt))
        }).ToListAsync(ct);
        return (linhas.Select(x => new LinhaAgricultor(x.Id, x.Nome, x.Telefone, x.Email, x.Provincia, x.Municipio, x.Fazendas, x.Area ?? 0m,
            x.Activas, new[] { x.UpdatedAt ?? x.CreatedAt, x.UltimaApolice ?? DateTime.MinValue, x.UltimoCaso ?? DateTime.MinValue }.Max())).ToList(), total);
    }

    private sealed class ParcelaCtx
    {
        public Guid ParcelaId { get; init; }
        public string ParcelaNome { get; init; } = "";
        public Guid FazendaId { get; init; }
        public string FazendaNome { get; init; } = "";
        public Provincia Provincia { get; init; }
        public string Municipio { get; init; } = "";
        public Guid AgricultorId { get; init; }
        public string AgricultorNome { get; init; } = "";
    }

    private IQueryable<ParcelaCtx> Contextos() =>
        from p in db.Parcelas
        join fz in db.Fazendas on p.FazendaId equals fz.Id
        join ag in db.Agricultores on fz.AgricultorId equals ag.Id
        select new ParcelaCtx
        {
            ParcelaId = p.Id, ParcelaNome = p.Nome, FazendaId = fz.Id, FazendaNome = fz.Nome, Provincia = fz.Localizacao.Provincia,
            Municipio = fz.Localizacao.Municipio, AgricultorId = ag.Id, AgricultorNome = ag.Nome
        };

    private static ContextoParcela Ctx(ParcelaCtx c) =>
        new(c.AgricultorId, c.AgricultorNome, c.FazendaId, c.FazendaNome, c.Provincia, c.Municipio, c.ParcelaId, c.ParcelaNome);

    public async Task<ContextoParcela?> ContextoAsync(Guid parcelaId, CancellationToken ct) =>
        await Contextos().Where(c => c.ParcelaId == parcelaId).FirstOrDefaultAsync(ct) is { } c ? Ctx(c) : null;

    public async Task<(IReadOnlyList<LinhaProposta> Itens, int Total)> PropostasAsync(FiltroLista f, EstadoProposta? estado, Guid? produtoId,
        Guid? agricultorId, CancellationToken ct)
    {
        var q = from pr in db.Propostas
                join c in Contextos() on pr.ParcelaId equals c.ParcelaId
                join prod in db.ProdutosSeguro on pr.ProdutoId equals prod.Id
                select new
                {
                    Pr = pr, C = c, ProdutoNome = prod.Nome,
                    Aceite = db.AceitacoesCondicoes.Any(x => x.PropostaId == pr.Id),
                    Pago = db.PagamentosPremio.Any(x => x.PropostaId == pr.Id && x.Estado == EstadoPagamentoPremio.Confirmado)
                };
        if (estado is { } e) q = q.Where(x => x.Pr.Estado == e);
        if (produtoId is { } pid) q = q.Where(x => x.Pr.ProdutoId == pid);
        if (agricultorId is { } aid) q = q.Where(x => x.C.AgricultorId == aid);
        if (f.Provincia is { } prov) q = q.Where(x => x.C.Provincia == prov);
        if (Termo(f.Q) is { } t)
            q = q.Where(x => (x.Pr.Referencia != null && x.Pr.Referencia.ToLower().Contains(t)) || x.C.AgricultorNome.ToLower().Contains(t)
                             || x.C.FazendaNome.ToLower().Contains(t));
        var total = await q.CountAsync(ct);
        var (skip, take) = Pagina(f.Pagina, f.Tamanho);
        var linhas = await q.OrderByDescending(x => x.Pr.CreatedAt).ThenBy(x => x.Pr.Id).Skip(skip).Take(take).ToListAsync(ct);
        return (linhas.Select(x => new LinhaProposta(x.Pr, Ctx(x.C), x.ProdutoNome, x.Aceite, x.Pago)).ToList(), total);
    }

    public async Task<(IReadOnlyList<LinhaApolice> Itens, int Total)> ApolicesAsync(FiltroLista f, EstadoApolice? estado, Guid? produtoId,
        Guid? agricultorId, CancellationToken ct)
    {
        var q = from ap in db.Apolices
                join c in Contextos() on ap.ParcelaId equals c.ParcelaId
                join prod in db.ProdutosSeguro on ap.ProdutoId equals (Guid?)prod.Id into prods
                from prod in prods.DefaultIfEmpty()
                select new { Ap = ap, C = c, ProdutoNome = prod != null ? prod.Nome : null, ProdutoVersao = prod != null ? (int?)prod.Versao : null };
        if (estado is { } e) q = q.Where(x => x.Ap.Estado == e);
        if (produtoId is { } pid) q = q.Where(x => x.Ap.ProdutoId == pid);
        if (agricultorId is { } aid) q = q.Where(x => x.C.AgricultorId == aid);
        if (f.Provincia is { } prov) q = q.Where(x => x.C.Provincia == prov);
        if (Termo(f.Q) is { } t)
            q = q.Where(x => (x.Ap.Referencia != null && x.Ap.Referencia.ToLower().Contains(t)) || x.Ap.Numero.ToLower().Contains(t)
                             || x.C.AgricultorNome.ToLower().Contains(t) || x.C.FazendaNome.ToLower().Contains(t));
        var total = await q.CountAsync(ct);
        var (skip, take) = Pagina(f.Pagina, f.Tamanho);
        var linhas = await q.OrderByDescending(x => x.Ap.CreatedAt).ThenBy(x => x.Ap.Id).Skip(skip).Take(take).ToListAsync(ct);
        return (linhas.Select(x => new LinhaApolice(x.Ap, Ctx(x.C), x.ProdutoNome, x.ProdutoVersao, ComPremio.Contains(x.Ap.Estado))).ToList(), total);
    }

    public async Task<(IReadOnlyList<LinhaCobranca> Itens, int Total)> CobrancasAsync(FiltroLista f, EstadoCobranca? estado, DateOnly hoje,
        CancellationToken ct)
    {
        var q = from pg in db.PagamentosPremio
                join pr in db.Propostas on pg.PropostaId equals pr.Id
                join c in Contextos() on pr.ParcelaId equals c.ParcelaId
                select new { Pg = pg, Pr = pr, C = c };
        q = estado switch
        {
            EstadoCobranca.Paga => q.Where(x => x.Pg.Estado == EstadoPagamentoPremio.Confirmado),
            EstadoCobranca.Excepcao => q.Where(x => x.Pg.Estado == EstadoPagamentoPremio.Falhado),
            EstadoCobranca.Expirada => q.Where(x => x.Pg.Estado == EstadoPagamentoPremio.Pendente && x.Pr.ExpiraEm < hoje),
            EstadoCobranca.Pendente => q.Where(x => x.Pg.Estado == EstadoPagamentoPremio.Pendente && x.Pr.ExpiraEm >= hoje),
            _ => q
        };
        if (f.Provincia is { } prov) q = q.Where(x => x.C.Provincia == prov);
        if (Termo(f.Q) is { } t)
            q = q.Where(x => (x.Pr.Referencia != null && x.Pr.Referencia.ToLower().Contains(t)) || x.C.AgricultorNome.ToLower().Contains(t)
                             || (x.Pg.ReferenciaPagamento != null && x.Pg.ReferenciaPagamento.Contains(t)));
        var total = await q.CountAsync(ct);
        var (skip, take) = Pagina(f.Pagina, f.Tamanho);
        var linhas = await q.OrderByDescending(x => x.Pg.PedidoEm).ThenBy(x => x.Pg.Id).Skip(skip).Take(take).ToListAsync(ct);
        return (linhas.Select(x => new LinhaCobranca(x.Pg, x.Pr, Ctx(x.C))).ToList(), total);
    }

    private IQueryable<LinhaPagamentoQ> PagamentosQ() =>
        from pg in db.PagamentosIndemnizacao
        join ap in db.Apolices on pg.ApoliceId equals ap.Id
        join c in Contextos() on ap.ParcelaId equals c.ParcelaId
        join ev in db.EventosSinistro on pg.EventoSinistroId equals ev.Id
        select new LinhaPagamentoQ { Pg = pg, C = c, ApRef = ap.Referencia, ApNumero = ap.Numero, EvRef = ev.Referencia };

    private sealed class LinhaPagamentoQ
    {
        public PagamentoIndemnizacao Pg { get; init; } = null!;
        public ParcelaCtx C { get; init; } = null!;
        public string? ApRef { get; init; }
        public string ApNumero { get; init; } = "";
        public string? EvRef { get; init; }
    }

    private static LinhaPagamento Linha(LinhaPagamentoQ x) => new(x.Pg, Ctx(x.C), x.ApRef, x.ApNumero, x.EvRef);

    public async Task<(IReadOnlyList<LinhaPagamento> Itens, int Total)> PagamentosAsync(FiltroLista f, EstadoPagamentoIndemnizacao? estado,
        CancellationToken ct)
    {
        var q = PagamentosQ();
        if (estado is { } e) q = q.Where(x => x.Pg.Estado == e);
        if (f.Provincia is { } prov) q = q.Where(x => x.C.Provincia == prov);
        if (Termo(f.Q) is { } t)
            q = q.Where(x => (x.Pg.Referencia != null && x.Pg.Referencia.ToLower().Contains(t)) || x.C.AgricultorNome.ToLower().Contains(t)
                             || (x.ApRef != null && x.ApRef.ToLower().Contains(t)) || (x.EvRef != null && x.EvRef.ToLower().Contains(t)));
        var total = await q.CountAsync(ct);
        var (skip, take) = Pagina(f.Pagina, f.Tamanho);
        var linhas = await q.OrderByDescending(x => x.Pg.CreatedAt).ThenBy(x => x.Pg.Id).Skip(skip).Take(take).ToListAsync(ct);
        return (linhas.Select(Linha).ToList(), total);
    }

    public async Task<LinhaPagamento?> PagamentoAsync(Guid id, CancellationToken ct) =>
        await PagamentosQ().Where(x => x.Pg.Id == id).FirstOrDefaultAsync(ct) is { } x ? Linha(x) : null;

    private IQueryable<LinhaEventoQ> EventosQ() =>
        from ev in db.EventosSinistro
        join ap in db.Apolices on ev.ApoliceId equals ap.Id
        join c in Contextos() on ap.ParcelaId equals c.ParcelaId
        join prod in db.ProdutosSeguro on ap.ProdutoId equals (Guid?)prod.Id into prods
        from prod in prods.DefaultIfEmpty()
        select new LinhaEventoQ
        {
            Ev = ev, C = c, ApNumero = ap.Numero, ApRef = ap.Referencia, ProdutoId = ap.ProdutoId,
            ProdutoNome = prod != null ? prod.Nome : null, ProdutoVersao = prod != null ? (int?)prod.Versao : null
        };

    private sealed class LinhaEventoQ
    {
        public EventoSinistro Ev { get; init; } = null!;
        public ParcelaCtx C { get; init; } = null!;
        public string ApNumero { get; init; } = "";
        public string? ApRef { get; init; }
        public Guid? ProdutoId { get; init; }
        public string? ProdutoNome { get; init; }
        public int? ProdutoVersao { get; init; }
    }

    private static LinhaEvento Linha(LinhaEventoQ x) => new(x.Ev, Ctx(x.C), x.ApNumero, x.ApRef, x.ProdutoId, x.ProdutoNome, x.ProdutoVersao);

    public async Task<(IReadOnlyList<LinhaEvento> Itens, int Total)> EventosAsync(FiltroEventos f, CancellationToken ct)
    {
        var q = EventosQ();
        if (f.Estado is { } e) q = q.Where(x => x.Ev.Estado == e);
        if (f.Consenso is { } cons) q = q.Where(x => x.Ev.Consenso == cons);
        if (f.ProdutoId is { } pid) q = q.Where(x => x.ProdutoId == pid);
        if (f.ApoliceId is { } aid) q = q.Where(x => x.Ev.ApoliceId == aid);
        if (f.AgricultorId is { } agid) q = q.Where(x => x.C.AgricultorId == agid);
        if (f.Provincia is { } prov) q = q.Where(x => x.C.Provincia == prov);
        if (f.JanelaDe is { } de) q = q.Where(x => x.Ev.JanelaFim >= de);
        if (f.JanelaAte is { } ate) q = q.Where(x => x.Ev.JanelaInicio <= ate);
        if (Termo(f.Q) is { } t)
            q = q.Where(x => (x.Ev.Referencia != null && x.Ev.Referencia.ToLower().Contains(t)) || x.C.AgricultorNome.ToLower().Contains(t)
                             || x.ApNumero.ToLower().Contains(t));
        var total = await q.CountAsync(ct);
        var (skip, take) = Pagina(f.Pagina, f.Tamanho);
        var linhas = await q.OrderByDescending(x => x.Ev.CreatedAt).ThenBy(x => x.Ev.Id).Skip(skip).Take(take).ToListAsync(ct);
        return (linhas.Select(Linha).ToList(), total);
    }

    public async Task<IReadOnlyDictionary<Guid, (int Inicio, int Fim)>> VigenciaProdutosAsync(IReadOnlyCollection<Guid> produtoIds, CancellationToken ct)
    {
        if (produtoIds.Count == 0) return new Dictionary<Guid, (int, int)>();
        var ids = produtoIds.Distinct().ToList();
        var r = await db.FasesCobertura.Where(x => ids.Contains(x.ProdutoId)).GroupBy(x => x.ProdutoId)
            .Select(g => new { g.Key, Inicio = g.Min(x => x.DiaInicio), Fim = g.Max(x => x.DiaFim) }).ToListAsync(ct);
        return r.ToDictionary(x => x.Key, x => (x.Inicio, x.Fim));
    }

    public async Task<CandidatosFila> CandidatosFilaAsync(int limitePorFonte, CancellationToken ct)
    {
        var propostas = await (from pr in db.Propostas
                               join c in Contextos() on pr.ParcelaId equals c.ParcelaId
                               join prod in db.ProdutosSeguro on pr.ProdutoId equals prod.Id
                               where pr.Estado == EstadoProposta.ProntaAEmitir
                               orderby pr.ExpiraEm
                               select new { Pr = pr, C = c, prod.Nome }).Take(limitePorFonte).ToListAsync(ct);
        var porVistoriar = await (from pr in db.Propostas
                                  join c in Contextos() on pr.ParcelaId equals c.ParcelaId
                                  join prod in db.ProdutosSeguro on pr.ProdutoId equals prod.Id
                                  where pr.Estado == EstadoProposta.Aceite
                                        && !db.Missoes.Any(m => m.PropostaId == pr.Id && m.Estado != EstadoMissao.Cancelada)
                                  orderby pr.ExpiraEm
                                  select new { Pr = pr, C = c, prod.Nome }).Take(limitePorFonte).ToListAsync(ct);
        var pagamentos = await PagamentosQ()
            .Where(x => x.Pg.Estado == EstadoPagamentoIndemnizacao.AAutorizar || x.Pg.Estado == EstadoPagamentoIndemnizacao.Excepcao)
            .OrderBy(x => x.Pg.CreatedAt).Take(limitePorFonte).ToListAsync(ct);
        var casos = await (from c in db.Casos
                           join ag in db.Agricultores on c.AgricultorId equals ag.Id
                           where c.Estado == EstadoCaso.Aberto && c.TriadoEm == null
                           orderby c.CreatedAt
                           select new { c, ag.Nome }).Take(limitePorFonte).ToListAsync(ct);
        var eventos = await EventosQ()
            .Where(x => x.Ev.Estado == EstadoEventoSinistro.EmRevisao || x.Ev.Estado == EstadoEventoSinistro.Confirmado)
            .OrderBy(x => x.Ev.CreatedAt).Take(limitePorFonte).ToListAsync(ct);
        var relatorios = await (from m in db.Missoes
                                join p in db.Parcelas on m.ParcelaId equals p.Id into ps
                                from p in ps.DefaultIfEmpty()
                                where m.EstadoRelatorio == EstadoRelatorioMissao.Enviado
                                orderby m.UpdatedAt
                                select new { m, Nome = p != null ? p.Nome : null }).Take(limitePorFonte).ToListAsync(ct);
        return new CandidatosFila(
            propostas.Select(x => new LinhaProposta(x.Pr, Ctx(x.C), x.Nome, true, true)).ToList(),
            pagamentos.Select(Linha).ToList(),
            casos.Select(x => (x.c, x.Nome)).ToList(),
            eventos.Select(Linha).ToList(),
            relatorios.Select(x => (x.m, x.Nome)).ToList(),
            porVistoriar.Select(x => new LinhaProposta(x.Pr, Ctx(x.C), x.Nome, true, false)).ToList());
    }

    public async Task<(string Tipo, Guid Id)?> ResolverReferenciaAsync(string referencia, CancellationToken ct)
    {
        var r = referencia.Trim().ToUpperInvariant();
        var formato = FormatoReferencia.PeloPrefixo(r);
        if (formato is null) return null;
        Guid? id = formato.Tipo switch
        {
            nameof(Proposta) => await db.Propostas.Where(x => x.Referencia == r).Select(x => (Guid?)x.Id).FirstOrDefaultAsync(ct),
            nameof(Apolice) => await db.Apolices.Where(x => x.Referencia == r).Select(x => (Guid?)x.Id).FirstOrDefaultAsync(ct),
            nameof(EventoSinistro) => await db.EventosSinistro.Where(x => x.Referencia == r).Select(x => (Guid?)x.Id).FirstOrDefaultAsync(ct),
            nameof(Caso) => await db.Casos.Where(x => x.Referencia == r || x.Numero == r).Select(x => (Guid?)x.Id).FirstOrDefaultAsync(ct),
            nameof(PagamentoIndemnizacao) => await db.PagamentosIndemnizacao.Where(x => x.Referencia == r).Select(x => (Guid?)x.Id).FirstOrDefaultAsync(ct),
            nameof(Missao) => await db.Missoes.Where(x => x.Referencia == r).Select(x => (Guid?)x.Id).FirstOrDefaultAsync(ct),
            _ => null
        };
        return id is { } g ? (formato.Tipo, g) : null;
    }

    public async Task<IReadOnlyList<QualidadeLocal>> QualidadeLocaisAsync(DateOnly de, DateOnly ate, CancellationToken ct)
    {
        var obs = from o in db.ObservacoesPrecipitacao
                  join l in db.LocaisObservacao on o.LocalObservacaoId equals l.Id
                  where l.Provincia != null && o.Inicio >= de && o.Inicio <= ate && o.Granularidade == Granularidade.Diaria
                  select new
                  {
                      Prov = l.Provincia!.Value, o.LocalObservacaoId, o.Inicio,
                      Valida = o.Milimetros != null && o.EstadoQualidade == EstadoQualidadeObservacao.Valida
                  };
        var r = await obs.GroupBy(x => new { x.Prov, x.LocalObservacaoId })
            .Select(g => new
            {
                g.Key.Prov, g.Key.LocalObservacaoId,
                Validos = g.Where(x => x.Valida).Select(x => x.Inicio).Distinct().Count(),
                EmFalta = g.Count(x => !x.Valida)
            }).ToListAsync(ct);
        return r.Select(x => new QualidadeLocal(x.LocalObservacaoId, x.Prov, x.Validos, x.EmFalta)).ToList();
    }

    public async Task<IReadOnlyList<LinhaMissao>> MissoesAsync(Guid? inspectorId, Guid? agricultorId, int limite, CancellationToken ct)
    {
        var q = from m in db.Missoes
                join c in Contextos() on m.ParcelaId equals c.ParcelaId
                where m.Estado != EstadoMissao.Cancelada
                select new { M = m, C = c };
        if (inspectorId is { } i) q = q.Where(x => x.M.InspectorId == i);
        if (agricultorId is { } a) q = q.Where(x => x.C.AgricultorId == a);
        var linhas = await q.OrderBy(x => x.M.DataLimite).ThenBy(x => x.M.Id).Take(Math.Clamp(limite, 1, 500)).ToListAsync(ct);
        return linhas.Select(x => new LinhaMissao(x.M, Ctx(x.C))).ToList();
    }
}
