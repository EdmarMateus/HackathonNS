using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

/// <summary>As revogações em massa carregam e gravam as entidades (sem ExecuteUpdate) para funcionar também em memória nos testes.</summary>
public class SessaoUtilizadorRepository(AppDbContext context) : ISessaoUtilizadorRepository
{
    public Task<SessaoUtilizador?> GetByIdAsync(Guid id, CancellationToken ct) =>
        context.SessoesUtilizador.FirstOrDefaultAsync(s => s.Id == id, ct);

    public Task<SessaoUtilizador?> GetByHashAsync(string hashRefresh, CancellationToken ct) =>
        context.SessoesUtilizador.FirstOrDefaultAsync(s => s.HashRefresh == hashRefresh, ct);

    public async Task AddAsync(SessaoUtilizador sessao, CancellationToken ct) => await context.SessoesUtilizador.AddAsync(sessao, ct);

    public Task<int> RevogarFamiliaAsync(Guid familiaId, MotivoRevogacaoSessao motivo, DateTime em, CancellationToken ct) =>
        RevogarAsync(context.SessoesUtilizador.Where(s => s.FamiliaId == familiaId), motivo, em, ct);

    public Task<int> RevogarDoUtilizadorAsync(Guid utilizadorId, MotivoRevogacaoSessao motivo, DateTime em, CancellationToken ct) =>
        RevogarAsync(context.SessoesUtilizador.Where(s => s.UtilizadorId == utilizadorId), motivo, em, ct);

    public Task<bool> FamiliaRevogadaAsync(Guid familiaId, CancellationToken ct) =>
        context.SessoesUtilizador.AnyAsync(s => s.FamiliaId == familiaId
            && s.MotivoRevogacao != null && s.MotivoRevogacao != MotivoRevogacaoSessao.Rodada, ct);

    /// <summary>Marca as activas com o motivo e, nas já rodadas, regista também o motivo final (fecha os access tokens delas).</summary>
    private async Task<int> RevogarAsync(IQueryable<SessaoUtilizador> consulta, MotivoRevogacaoSessao motivo, DateTime em, CancellationToken ct)
    {
        var sessoes = await consulta.Where(s => s.RevogadoEm == null || s.MotivoRevogacao == MotivoRevogacaoSessao.Rodada).ToListAsync(ct);
        foreach (var s in sessoes)
        {
            s.RevogadoEm ??= em;
            s.MotivoRevogacao = motivo;
        }
        await context.SaveChangesAsync(ct);
        return sessoes.Count;
    }
}
