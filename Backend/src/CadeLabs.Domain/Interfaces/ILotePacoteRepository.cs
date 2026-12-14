using CadeLabs.Domain.Entities;

namespace CadeLabs.Domain.Interfaces;

public interface ILotePacoteRepository
{
    Task<LotePacote?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<LotePacote?> GetByFonteEHashAsync(Guid fonteDadosId, string hashSha256, CancellationToken ct);
    Task AddAsync(LotePacote pacote, CancellationToken ct);
}
