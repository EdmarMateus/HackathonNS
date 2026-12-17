using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class PagamentoIndemnizacaoRepository(AppDbContext db) : IPagamentoIndemnizacaoRepository
{
    public Task<PagamentoIndemnizacao?> GetByIdAsync(Guid id, CancellationToken ct) =>
        db.PagamentosIndemnizacao.FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task<PagamentoIndemnizacao?> GetByEventoAsync(Guid eventoSinistroId, CancellationToken ct) =>
        db.PagamentosIndemnizacao.Local.FirstOrDefault(x => x.EventoSinistroId == eventoSinistroId)
        ?? await db.PagamentosIndemnizacao.FirstOrDefaultAsync(x => x.EventoSinistroId == eventoSinistroId, ct);

    public async Task AddAsync(PagamentoIndemnizacao pagamento, CancellationToken ct) => await db.PagamentosIndemnizacao.AddAsync(pagamento, ct);
}

public class AnexoRepository(AppDbContext db) : IAnexoRepository
{
    public async Task AddAsync(Anexo anexo, CancellationToken ct) => await db.Anexos.AddAsync(anexo, ct);

    public async Task<IReadOnlyList<Anexo>> ListAsync(DonoAnexo dono, Guid donoId, CancellationToken ct) =>
        await db.Anexos.AsNoTracking().Where(a => a.Dono == dono && a.DonoId == donoId).OrderBy(a => a.CreatedAt)
            .Select(a => new Anexo
            {
                Id = a.Id, Dono = a.Dono, DonoId = a.DonoId, NomeFicheiro = a.NomeFicheiro, TipoConteudo = a.TipoConteudo, Tamanho = a.Tamanho,
                Sha256 = a.Sha256, Legenda = a.Legenda, CapturadoEm = a.CapturadoEm, Latitude = a.Latitude, Longitude = a.Longitude,
                CarregadoPor = a.CarregadoPor, CarregadoPorSub = a.CarregadoPorSub, CreatedAt = a.CreatedAt
            }).ToListAsync(ct);

    public Task<Anexo?> GetAsync(DonoAnexo dono, Guid donoId, Guid id, CancellationToken ct) =>
        db.Anexos.FirstOrDefaultAsync(a => a.Id == id && a.Dono == dono && a.DonoId == donoId, ct);

    public Task<int> ContarAsync(DonoAnexo dono, Guid donoId, CancellationToken ct) =>
        db.Anexos.CountAsync(a => a.Dono == dono && a.DonoId == donoId, ct);

    public Task<Anexo?> GetPorShaAsync(DonoAnexo dono, Guid donoId, string sha256, CancellationToken ct) =>
        db.Anexos.AsNoTracking().Where(a => a.Dono == dono && a.DonoId == donoId && a.Sha256 == sha256)
            .Select(a => new Anexo
            {
                Id = a.Id, Dono = a.Dono, DonoId = a.DonoId, NomeFicheiro = a.NomeFicheiro, TipoConteudo = a.TipoConteudo, Tamanho = a.Tamanho,
                Sha256 = a.Sha256, Legenda = a.Legenda, CapturadoEm = a.CapturadoEm, Latitude = a.Latitude, Longitude = a.Longitude,
                CarregadoPor = a.CarregadoPor, CarregadoPorSub = a.CarregadoPorSub, CreatedAt = a.CreatedAt
            }).FirstOrDefaultAsync(ct);

    public void Remover(Anexo anexo) => db.Anexos.Remove(anexo);
}

public class RelatorioMissaoRepository(AppDbContext db) : IRelatorioMissaoRepository
{
    public Task<RelatorioMissaoVersao?> RascunhoAsync(Guid missaoId, CancellationToken ct) =>
        db.RelatoriosMissao.FirstOrDefaultAsync(r => r.MissaoId == missaoId && r.Versao == 0, ct);

    public async Task<IReadOnlyList<RelatorioMissaoVersao>> VersoesAsync(Guid missaoId, CancellationToken ct) =>
        await db.RelatoriosMissao.Where(r => r.MissaoId == missaoId && r.Versao > 0).OrderBy(r => r.Versao).ToListAsync(ct);

    public async Task AddAsync(RelatorioMissaoVersao versao, CancellationToken ct) => await db.RelatoriosMissao.AddAsync(versao, ct);

    public async Task<IReadOnlyList<ComplementoMissao>> ComplementosAsync(Guid missaoId, CancellationToken ct) =>
        await db.ComplementosMissao.Where(c => c.MissaoId == missaoId).OrderBy(c => c.RevistoEm).ToListAsync(ct);

    public async Task AddComplementoAsync(ComplementoMissao complemento, CancellationToken ct) => await db.ComplementosMissao.AddAsync(complemento, ct);
}

public class ChaveIdempotenciaRepository(AppDbContext db) : IChaveIdempotenciaRepository
{
    public Task<ChaveIdempotencia?> GetAsync(string ambito, string chave, CancellationToken ct) =>
        db.ChavesIdempotencia.AsNoTracking().FirstOrDefaultAsync(c => c.Ambito == ambito && c.Chave == chave, ct);

    public async Task AddAsync(ChaveIdempotencia chave, CancellationToken ct) => await db.ChavesIdempotencia.AddAsync(chave, ct);

    public async Task<int> RemoverExpiradasAsync(DateTime agoraUtc, CancellationToken ct)
    {
        var velhas = await db.ChavesIdempotencia.Where(c => c.ExpiraEm < agoraUtc).Take(500).ToListAsync(ct);
        db.ChavesIdempotencia.RemoveRange(velhas);
        return velhas.Count;
    }

    public async Task<(int Total, int Concluidas, DateTime? Ultima)> ResumoActorAsync(string actorSub, CancellationToken ct)
    {
        var q = db.ChavesIdempotencia.Where(c => c.ActorSub == actorSub);
        return (await q.CountAsync(ct), await q.CountAsync(c => c.Concluida, ct), await q.MaxAsync(c => (DateTime?)c.CreatedAt, ct));
    }
}
