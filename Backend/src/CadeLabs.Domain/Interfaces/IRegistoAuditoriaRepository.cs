using CadeLabs.Domain.Entities;

namespace CadeLabs.Domain.Interfaces;

public interface IRegistoAuditoriaRepository
{
    Task AddAsync(RegistoAuditoria registo, CancellationToken ct);
    Task<IReadOnlyList<RegistoAuditoria>> ListAsync(string? entidade, string? actor, int limite, CancellationToken ct);
}
