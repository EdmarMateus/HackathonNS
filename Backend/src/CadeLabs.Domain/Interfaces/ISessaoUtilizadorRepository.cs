using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Interfaces;

public interface ISessaoUtilizadorRepository
{
    Task<SessaoUtilizador?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<SessaoUtilizador?> GetByHashAsync(string hashRefresh, CancellationToken ct);
    Task AddAsync(SessaoUtilizador sessao, CancellationToken ct);
    /// <summary>Revoga (gravando já) todas as sessões ainda activas da família.</summary>
    Task<int> RevogarFamiliaAsync(Guid familiaId, MotivoRevogacaoSessao motivo, DateTime em, CancellationToken ct);
    /// <summary>Revoga (gravando já) todas as sessões ainda activas do utilizador.</summary>
    Task<int> RevogarDoUtilizadorAsync(Guid utilizadorId, MotivoRevogacaoSessao motivo, DateTime em, CancellationToken ct);
    /// <summary>A família tem alguma revogação que não seja rotação? (saída, bloqueio, reutilização...)</summary>
    Task<bool> FamiliaRevogadaAsync(Guid familiaId, CancellationToken ct);
}
