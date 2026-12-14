using CadeLabs.Domain.Entities;

namespace CadeLabs.Domain.Interfaces;

public interface ICamadaGeograficaRepository
{
    Task<CamadaGeografica?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<CamadaGeografica?> GetByHashAsync(string hashSha256, CancellationToken ct);
    Task<IReadOnlyList<CamadaGeografica>> ListAsync(CancellationToken ct);
    Task AddAsync(CamadaGeografica camada, CancellationToken ct);
}
