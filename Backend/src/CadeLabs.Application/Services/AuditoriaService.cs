using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

public class AuditoriaService(IRegistoAuditoriaRepository repository, IActorContext actor, IClock clock) : IAuditoriaService
{
    public const string NomeSistema = "Sistema, regra automática";

    public Task RegistarAsync(string accao, string entidade, Guid? entidadeId, string detalhe, CancellationToken ct) =>
        AddAsync(actor.Perfil, actor.Nome, accao, entidade, entidadeId, detalhe, ct);

    public Task RegistarSistemaAsync(string accao, string entidade, Guid? entidadeId, string detalhe, CancellationToken ct) =>
        AddAsync(PerfilActor.Sistema, NomeSistema, accao, entidade, entidadeId, detalhe, ct);

    public async Task<IReadOnlyList<RegistoAuditoriaResponse>> ListAsync(string? entidade, string? actorNome, int limit, CancellationToken ct) =>
        (await repository.ListAsync(Limpar(entidade), Limpar(actorNome), Math.Clamp(limit, 1, 500), ct))
            .Select(r => new RegistoAuditoriaResponse(r.Id, r.Em, r.Perfil.ToString(), r.Actor, r.Accao, r.Entidade, r.EntidadeId, r.Detalhe))
            .ToList();

    private Task AddAsync(PerfilActor perfil, string nome, string accao, string entidade, Guid? entidadeId, string detalhe, CancellationToken ct) =>
        repository.AddAsync(new RegistoAuditoria
        {
            Em = clock.AgoraUtc,
            Perfil = perfil,
            Actor = nome.Length > 150 ? nome[..150] : nome,
            Accao = accao,
            Entidade = entidade,
            EntidadeId = entidadeId,
            Detalhe = detalhe.Length > 2000 ? detalhe[..2000] : detalhe
        }, ct);

    private static string? Limpar(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
