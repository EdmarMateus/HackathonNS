using CadeLabs.Application.DTOs.Response;

namespace CadeLabs.Application.Interfaces;

public interface IAuditoriaService
{
    /// <summary>Regista em nome do actor do pedido. Grava com o próximo SaveChanges do pedido.</summary>
    Task RegistarAsync(string accao, string entidade, Guid? entidadeId, string detalhe, CancellationToken ct);

    /// <summary>Regista em nome do sistema (regras automáticas do motor).</summary>
    Task RegistarSistemaAsync(string accao, string entidade, Guid? entidadeId, string detalhe, CancellationToken ct);

    Task<IReadOnlyList<RegistoAuditoriaResponse>> ListAsync(string? entidade, string? actor, int limit, CancellationToken ct);
}
