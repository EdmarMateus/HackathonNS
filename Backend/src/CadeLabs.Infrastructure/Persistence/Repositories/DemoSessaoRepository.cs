using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;
using CadeLabs.Domain.Regras;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

/// <summary>A chuva de cada apólice DEMO é uma versão da fonte DEMO com o número da apólice.</summary>
public class DemoSessaoRepository(AppDbContext db) : IDemoSessaoRepository
{
    private static readonly TipoNotificacao[] AvisosDeEvento = [TipoNotificacao.Indemnizacao, TipoNotificacao.SemIndemnizacao];

    private IQueryable<ObservacaoPrecipitacao> Chuva(string numero) =>
        from o in db.ObservacoesPrecipitacao.IgnoreQueryFilters()
        join v in db.VersoesConjuntoDados on o.VersaoId equals v.Id
        join f in db.FontesDados on v.FonteDadosId equals f.Id
        where f.Codigo == MarcaDemo.Fonte && v.Versao == numero && o.OrigemDados == MarcaDemo.OrigemObservacao
        select o;

    public async Task<IReadOnlyList<ParcelaDemo>> ParcelasMarcadasAsync(CancellationToken ct) =>
        (await (from p in db.Parcelas.AsNoTracking()
                join fz in db.Fazendas on p.FazendaId equals fz.Id
                join a in db.Agricultores on fz.AgricultorId equals a.Id
                where p.AreaMedidaHa != null && p.Provincia != null // só um ponto não chega
                orderby a.Nome, p.Nome
                select new { p, Agricultor = a.Nome, Fazenda = fz.Nome }).ToListAsync(ct))
        .Select(x => new ParcelaDemo(x.p, x.Agricultor, x.Fazenda)).ToList();

    /// <summary>Números das apólices com chuva injectada.</summary>
    private IQueryable<string> ComChuva() =>
        from v in db.VersoesConjuntoDados join f in db.FontesDados on v.FonteDadosId equals f.Id where f.Codigo == MarcaDemo.Fonte select v.Versao;

    private IQueryable<Apolice> Reais() => db.Apolices.AsNoTracking().Where(a => !a.Numero.StartsWith(MarcaDemo.Apolice) && a.Estado == EstadoApolice.Activa && a.PeriodoInicio != null);

    public async Task<IReadOnlyList<Apolice>> ApolicesAsync(CancellationToken ct) =>
        await db.Apolices.AsNoTracking().Where(a => a.Numero.StartsWith(MarcaDemo.Apolice) || ComChuva().Contains(a.Numero)).OrderByDescending(a => a.CreatedAt).ToListAsync(ct);

    public async Task<Apolice?> ApoliceAsync(Guid id, CancellationToken ct) =>
        await db.Apolices.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id && a.Numero.StartsWith(MarcaDemo.Apolice), ct)
        ?? await Reais().FirstOrDefaultAsync(a => a.Id == id, ct);

    public async Task<IReadOnlyList<ApoliceReal>> ApolicesReaisAsync(int limite, CancellationToken ct) =>
        (await (from a in Reais()
                join p in db.Parcelas on a.ParcelaId equals p.Id
                join fz in db.Fazendas on p.FazendaId equals fz.Id
                join ag in db.Agricultores on fz.AgricultorId equals ag.Id
                where !ComChuva().Contains(a.Numero)
                orderby a.CreatedAt descending
                select new { a.Id, a.Numero, Parcela = p.Nome, Agricultor = ag.Nome, a.Cultura }).Take(limite).ToListAsync(ct))
        .Select(x => new ApoliceReal(x.Id, x.Numero, x.Parcela, x.Agricultor, x.Cultura)).ToList();

    public async Task<IReadOnlyList<PropostaPorConcluir>> PropostasPorConcluirAsync(int limite, CancellationToken ct) =>
        (await (from x in db.Propostas.AsNoTracking()
                join p in db.Parcelas on x.ParcelaId equals p.Id
                join fz in db.Fazendas on p.FazendaId equals fz.Id
                join ag in db.Agricultores on fz.AgricultorId equals ag.Id
                where (x.Referencia == null || !x.Referencia.StartsWith(MarcaDemo.Proposta))
                      && (x.Estado == EstadoProposta.Aceite || x.Estado == EstadoProposta.PremioPendente || x.Estado == EstadoProposta.ProntaAEmitir)
                orderby x.CreatedAt descending
                select new { x.Id, x.Referencia, Parcela = p.Nome, Agricultor = ag.Nome, x.Cultura, x.Estado, x.PremioTotal }).Take(limite).ToListAsync(ct))
        .Select(x => new PropostaPorConcluir(x.Id, x.Referencia, x.Parcela, x.Agricultor, x.Cultura, x.Estado, x.PremioTotal)).ToList();

    public Task<Notificacao?> NotificacaoDoEventoAsync(Guid apoliceId, CancellationToken ct) =>
        db.Notificacoes.AsNoTracking().Where(n => n.ApoliceId == apoliceId && AvisosDeEvento.Contains(n.Tipo)).OrderByDescending(n => n.CriadaEm).FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<ChuvaDemo>> ChuvaAsync(string numero, CancellationToken ct) =>
        await Chuva(numero).AsNoTracking().OrderBy(o => o.Inicio).Select(o => new ChuvaDemo(o.Inicio, o.Milimetros ?? 0m, o.LinhaOrigem ?? "")).ToListAsync(ct);

    public async Task GravarChuvaAsync(string numero, Guid? localId, double latitude, double longitude, string cenario, IReadOnlyDictionary<DateOnly, decimal> dias, DateTime em, CancellationToken ct)
    {
        db.ObservacoesPrecipitacao.RemoveRange(await Chuva(numero).ToListAsync(ct));
        await db.SaveChangesAsync(ct); // a chave única da observação não deixa apagar e gravar o mesmo dia de uma vez

        var fonte = await db.FontesDados.FirstOrDefaultAsync(f => f.Codigo == MarcaDemo.Fonte, ct);
        if (fonte is null)
            db.FontesDados.Add(fonte = new FonteDados
            {
                Codigo = MarcaDemo.Fonte, Nome = "Chuva injectada na demonstração (SIMULADO)", Tipo = TipoFonteDados.Estacao, Papel = PapelFonte.Desactivada,
                Estado = EstadoFonte.Quarentena, Activa = false, TipoAdapter = "FonteSimulada", Justificacao = "Modo demonstração. Nunca entra na normal nem no prémio."
            });
        var versao = await db.VersoesConjuntoDados.FirstOrDefaultAsync(v => v.FonteDadosId == fonte.Id && v.Versao == numero, ct);
        if (versao is null) db.VersoesConjuntoDados.Add(versao = new VersaoConjuntoDados { FonteDadosId = fonte.Id, Versao = numero });
        if (localId is null)
        {
            var local = await db.LocaisObservacao.FirstOrDefaultAsync(l => l.Codigo == numero, ct);
            if (local is null)
                db.LocaisObservacao.Add(local = new LocalObservacao
                {
                    Codigo = numero, Tipo = TipoLocalObservacao.Celula, Latitude = latitude, Longitude = longitude, Estado = EstadoLocalObservacao.PorValidar
                });
            localId = local.Id;
        }
        db.ObservacoesPrecipitacao.AddRange(dias.Select(d => new ObservacaoPrecipitacao
        {
            FonteDadosId = fonte.Id, VersaoId = versao.Id, LocalObservacaoId = localId.Value, Inicio = d.Key, Fim = d.Key, Granularidade = Granularidade.Diaria,
            Milimetros = d.Value, Qualidade = QualidadeObservacao.Actualizado, IngeridaEm = em, HashOrigem = MarcaDemo.OrigemObservacao,
            LinhaOrigem = cenario, OrigemDados = MarcaDemo.OrigemObservacao
        }));
        await db.SaveChangesAsync(ct);
    }

    public async Task ApagarDiasAsync(string numero, DateOnly inicio, DateOnly fim, CancellationToken ct)
    {
        db.ObservacoesPrecipitacao.RemoveRange(await Chuva(numero).Where(o => o.Inicio >= inicio && o.Inicio <= fim).ToListAsync(ct));
        await db.SaveChangesAsync(ct);
    }

    public async Task LimparEventosAsync(Guid apoliceId, CancellationToken ct)
    {
        var numero = await db.Apolices.Where(a => a.Id == apoliceId).Select(a => a.Numero).FirstOrDefaultAsync(ct);
        if (!MarcaDemo.EhApolice(numero))
        {
            await LimparEventosReaisAsync(apoliceId, ct);
            await db.SaveChangesAsync(ct);
            return;
        }
        var demo = new List<Guid> { apoliceId };
        await MarcarEventosAsync(demo, ct);
        await Remover(db.Notificacoes.Where(n => n.ApoliceId != null && demo.Contains(n.ApoliceId.Value) && AvisosDeEvento.Contains(n.Tipo)), ct);
        await db.SaveChangesAsync(ct);
    }

    public async Task<int> LimparAsync(Guid? parcelaId, CancellationToken ct)
    {
        db.ChangeTracker.Clear(); // nada do que ficou a meio de um pedido falhado se grava
        var apolices = await db.Apolices.Where(a => a.Numero.StartsWith(MarcaDemo.Apolice) && (parcelaId == null || a.ParcelaId == parcelaId)).ToListAsync(ct);
        var propostas = await db.Propostas.Where(p => p.Referencia != null && p.Referencia.StartsWith(MarcaDemo.Proposta) && (parcelaId == null || p.ParcelaId == parcelaId)).ToListAsync(ct);
        var ids = apolices.Select(a => a.Id).ToList();
        var propostaIds = propostas.Select(p => p.Id).ToList();
        var numeros = apolices.Select(a => a.Numero).ToList();

        await MarcarEventosAsync(ids, ct);
        if (parcelaId is null) await LimparEventosReaisAsync(null, ct);
        await MissoesAsync(db.Missoes.Where(m => m.PropostaId != null && propostaIds.Contains(m.PropostaId.Value)), ct);
        await Remover(db.Notificacoes.Where(n => n.ApoliceId != null && ids.Contains(n.ApoliceId.Value)), ct);
        await Remover(db.NotificacoesEquipa.Where(n => n.PropostaId != null && propostaIds.Contains(n.PropostaId.Value)), ct);
        await Remover(db.Indemnizacoes.Where(i => ids.Contains(i.ApoliceId)), ct);
        await Remover(db.Endossos.Where(e => ids.Contains(e.ApoliceId)), ct);
        await Remover(db.AceitacoesCondicoes.Where(a => propostaIds.Contains(a.PropostaId)), ct);
        await Remover(db.PagamentosPremio.Where(p => propostaIds.Contains(p.PropostaId)), ct);
        db.Apolices.RemoveRange(apolices);
        db.Propostas.RemoveRange(propostas);

        // A chuva: a da parcela, ou toda a fonte DEMO (com a fonte).
        var fontes = await db.FontesDados.Where(f => f.Codigo == MarcaDemo.Fonte).ToListAsync(ct);
        var fonteIds = fontes.Select(f => f.Id).ToList();
        var versoes = await db.VersoesConjuntoDados.Where(v => fonteIds.Contains(v.FonteDadosId) && (parcelaId == null || numeros.Contains(v.Versao))).ToListAsync(ct);
        var versaoIds = versoes.Select(v => v.Id).ToList();
        var codigos = versoes.Select(v => v.Versao).ToList();
        await Remover(db.ObservacoesPrecipitacao.IgnoreQueryFilters().Where(o => versaoIds.Contains(o.VersaoId) && o.OrigemDados == MarcaDemo.OrigemObservacao), ct);
        await Remover(db.LocaisObservacao.Where(l => codigos.Contains(l.Codigo)), ct);
        db.VersoesConjuntoDados.RemoveRange(versoes);
        if (parcelaId is null) db.FontesDados.RemoveRange(fontes);
        await db.SaveChangesAsync(ct);
        return apolices.Count;
    }

    private async Task MarcarEventosAsync(IReadOnlyCollection<Guid> apolices, CancellationToken ct)
    {
        var eventos = await db.EventosSinistro.Where(e => apolices.Contains(e.ApoliceId)).ToListAsync(ct);
        var ids = eventos.Select(e => e.Id).ToList();
        var casos = await db.Casos.Where(c => c.ApoliceId != null && apolices.Contains(c.ApoliceId.Value)).ToListAsync(ct);
        var casoIds = casos.Select(c => c.Id).ToList();
        await MissoesAsync(db.Missoes.Where(m => (m.EventoSinistroId != null && ids.Contains(m.EventoSinistroId.Value)) || (m.CasoId != null && casoIds.Contains(m.CasoId.Value))), ct);
        await Remover(db.Anexos.Where(x => x.Dono == DonoAnexo.Caso && casoIds.Contains(x.DonoId)), ct);
        await Remover(db.CasoEventos.Where(e => casoIds.Contains(e.CasoId)), ct);
        db.Casos.RemoveRange(casos);
        await Remover(db.PagamentosIndemnizacao.Where(p => apolices.Contains(p.ApoliceId)), ct);
        await Remover(db.PedidosDuplicados.Where(d => apolices.Contains(d.ApoliceId)), ct);
        await Remover(db.DecisoesOperador.Where(d => ids.Contains(d.EventoSinistroId)), ct);
        db.EventosSinistro.RemoveRange(eventos);
    }

    /// <summary>Apólices reais: sai só o que a demonstração criou (eventos EVT-DEMO-… e o que depende deles). Os casos e os eventos reais ficam.</summary>
    private async Task LimparEventosReaisAsync(Guid? apoliceId, CancellationToken ct)
    {
        var eventos = await (from e in db.EventosSinistro
                             join a in db.Apolices on e.ApoliceId equals a.Id
                             where e.Referencia != null && e.Referencia.StartsWith(MarcaDemo.Evento) && !a.Numero.StartsWith(MarcaDemo.Apolice) && (apoliceId == null || a.Id == apoliceId)
                             select e).ToListAsync(ct);
        var ids = eventos.Select(e => e.Id).ToList();
        var apolices = eventos.Select(e => e.ApoliceId).Distinct().ToList();
        await MissoesAsync(db.Missoes.Where(m => m.EventoSinistroId != null && ids.Contains(m.EventoSinistroId.Value)), ct);
        await Remover(db.PagamentosIndemnizacao.Where(p => ids.Contains(p.EventoSinistroId)), ct);
        await Remover(db.PedidosDuplicados.Where(d => ids.Contains(d.EventoSinistroId)), ct);
        await Remover(db.DecisoesOperador.Where(d => ids.Contains(d.EventoSinistroId)), ct);
        await Remover(db.Notificacoes.Where(n => n.ApoliceId != null && apolices.Contains(n.ApoliceId.Value) && AvisosDeEvento.Contains(n.Tipo) && n.Titulo.StartsWith(MarcaDemo.Aviso)), ct);
        db.EventosSinistro.RemoveRange(eventos);
    }

    private async Task MissoesAsync(IQueryable<Missao> q, CancellationToken ct)
    {
        var missoes = await q.ToListAsync(ct);
        var ids = missoes.Select(m => m.Id).ToList();
        await Remover(db.Anexos.Where(x => x.Dono == DonoAnexo.Missao && ids.Contains(x.DonoId)), ct);
        await Remover(db.ComplementosMissao.Where(x => ids.Contains(x.MissaoId)), ct);
        await Remover(db.RelatoriosMissao.Where(x => ids.Contains(x.MissaoId)), ct);
        await Remover(db.NotificacoesEquipa.Where(x => x.MissaoId != null && ids.Contains(x.MissaoId.Value)), ct);
        db.Missoes.RemoveRange(missoes);
    }

    private async Task Remover<T>(IQueryable<T> q, CancellationToken ct) where T : class => db.Set<T>().RemoveRange(await q.ToListAsync(ct));
}
