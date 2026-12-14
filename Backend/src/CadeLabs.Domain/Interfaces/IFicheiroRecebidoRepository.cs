using CadeLabs.Domain.Entities;

namespace CadeLabs.Domain.Interfaces;

public interface IFicheiroRecebidoRepository
{
    Task<bool> ExistsByHashAsync(string hash, CancellationToken ct);
    Task<FicheiroRecebido?> GetByHashAsync(string hash, CancellationToken ct);
    Task AddAsync(FicheiroRecebido ficheiro, CancellationToken ct);
}
