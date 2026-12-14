using CadeLabs.Domain.Entities;

namespace CadeLabs.Domain.Interfaces;

public interface IAtribuicaoFonteRepository
{
    Task<IReadOnlyList<AtribuicaoFonte>> ListAsync(CancellationToken ct);
}
