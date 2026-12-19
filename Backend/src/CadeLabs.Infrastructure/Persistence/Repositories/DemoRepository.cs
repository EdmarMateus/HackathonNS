using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class DemoRepository(AppDbContext context) : IDemoRepository
{
    public const string PrefixoNome = "[DEMO]";

    public async Task<int> RemoverAgricultoresDemoAsync(IReadOnlyCollection<string>? emails, CancellationToken ct)
    {
        var agricultores = context.Agricultores.Where(a => a.Nome.StartsWith(PrefixoNome));
        if (emails is not null)
        {
            var lista = emails.Select(e => e.ToLowerInvariant()).ToArray();
            agricultores = agricultores.Where(a => lista.Contains(a.Email));
        }

        var agricultorIds = await agricultores.Select(a => a.Id).ToListAsync(ct);
        if (agricultorIds.Count == 0)
            return 0;

        var fazendaIds = context.Fazendas.Where(f => agricultorIds.Contains(f.AgricultorId)).Select(f => f.Id);
        var parcelaIds = context.Parcelas.Where(p => fazendaIds.Contains(p.FazendaId)).Select(p => p.Id);
        var apoliceIds = context.Apolices.Where(a => parcelaIds.Contains(a.ParcelaId)).Select(a => a.Id);

        await using var tx = await context.Database.BeginTransactionAsync(ct);
        await context.Notificacoes
            .Where(n => agricultorIds.Contains(n.AgricultorId) || (n.ApoliceId != null && apoliceIds.Contains(n.ApoliceId.Value)))
            .ExecuteDeleteAsync(ct);
        var casoIds = context.Casos
            .Where(c => agricultorIds.Contains(c.AgricultorId) || (c.ApoliceId != null && apoliceIds.Contains(c.ApoliceId.Value)))
            .Select(c => c.Id);
        // Painéis e campo: missões das parcelas (com relatórios, complementos e evidências), anexos dos casos e pagamentos PAY-….
        var missaoIds = context.Missoes.Where(m => parcelaIds.Contains(m.ParcelaId) || (m.CasoId != null && casoIds.Contains(m.CasoId.Value)))
            .Select(m => m.Id);
        await context.Anexos.Where(x => (x.Dono == DonoAnexo.Missao && missaoIds.Contains(x.DonoId))
                                        || (x.Dono == DonoAnexo.Caso && casoIds.Contains(x.DonoId))).ExecuteDeleteAsync(ct);
        await context.ComplementosMissao.Where(x => missaoIds.Contains(x.MissaoId)).ExecuteDeleteAsync(ct);
        await context.RelatoriosMissao.Where(x => missaoIds.Contains(x.MissaoId)).ExecuteDeleteAsync(ct);
        await context.Missoes.Where(m => parcelaIds.Contains(m.ParcelaId) || (m.CasoId != null && casoIds.Contains(m.CasoId.Value)))
            .ExecuteDeleteAsync(ct);
        await context.PagamentosIndemnizacao.Where(p => apoliceIds.Contains(p.ApoliceId)).ExecuteDeleteAsync(ct);
        await context.CasoEventos.Where(e => casoIds.Contains(e.CasoId)).ExecuteDeleteAsync(ct);
        await context.Casos
            .Where(c => agricultorIds.Contains(c.AgricultorId) || (c.ApoliceId != null && apoliceIds.Contains(c.ApoliceId.Value)))
            .ExecuteDeleteAsync(ct);
        await context.Indemnizacoes.Where(i => apoliceIds.Contains(i.ApoliceId)).ExecuteDeleteAsync(ct);
        await context.Endossos.Where(e => apoliceIds.Contains(e.ApoliceId)).ExecuteDeleteAsync(ct);
        var eventoIds = context.EventosSinistro.Where(e => apoliceIds.Contains(e.ApoliceId)).Select(e => e.Id);
        await context.PedidosDuplicados.Where(d => apoliceIds.Contains(d.ApoliceId)).ExecuteDeleteAsync(ct);
        await context.DecisoesOperador.Where(d => eventoIds.Contains(d.EventoSinistroId)).ExecuteDeleteAsync(ct);
        await context.EventosSinistro.Where(e => apoliceIds.Contains(e.ApoliceId)).ExecuteDeleteAsync(ct);
        await context.Apolices.Where(a => parcelaIds.Contains(a.ParcelaId)).ExecuteDeleteAsync(ct);
        var propostaIds = context.Propostas.Where(p => parcelaIds.Contains(p.ParcelaId)).Select(p => p.Id);
        await context.AceitacoesCondicoes.Where(a => propostaIds.Contains(a.PropostaId)).ExecuteDeleteAsync(ct);
        await context.PagamentosPremio.Where(p => propostaIds.Contains(p.PropostaId)).ExecuteDeleteAsync(ct);
        await context.Propostas.Where(p => parcelaIds.Contains(p.ParcelaId)).ExecuteDeleteAsync(ct);
        await context.ParcelaCulturas.Where(pc => parcelaIds.Contains(pc.ParcelaId)).ExecuteDeleteAsync(ct);
        await context.IndicesVegetacao.Where(i => i.ParcelaId != null && parcelaIds.Contains(i.ParcelaId.Value)).ExecuteDeleteAsync(ct);
        await context.Parcelas.Where(p => fazendaIds.Contains(p.FazendaId)).ExecuteDeleteAsync(ct);
        await context.Fazendas.Where(f => agricultorIds.Contains(f.AgricultorId)).ExecuteDeleteAsync(ct);
        var removidos = await context.Agricultores.Where(a => agricultorIds.Contains(a.Id)).ExecuteDeleteAsync(ct);
        await tx.CommitAsync(ct);

        context.ChangeTracker.Clear();
        return removidos;
    }
}
