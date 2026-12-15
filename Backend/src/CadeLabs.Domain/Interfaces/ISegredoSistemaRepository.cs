using CadeLabs.Domain.Entities;

namespace CadeLabs.Domain.Interfaces;

public interface ISegredoSistemaRepository
{
    Task<SegredoSistema?> GetByNomeAsync(string nome, CancellationToken ct);
    Task AddAsync(SegredoSistema segredo, CancellationToken ct);
    /// <summary>Cria ou substitui o valor (gravado no SaveChanges seguinte).</summary>
    Task DefinirAsync(string nome, string valor, CancellationToken ct);
}
