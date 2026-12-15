using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Interfaces;

public interface IEventoSegurancaRepository
{
    Task AddAsync(EventoSeguranca evento, CancellationToken ct);
    Task<IReadOnlyList<EventoSeguranca>> ListAsync(TipoEventoSeguranca? tipo, Guid? utilizadorId, int limite, CancellationToken ct);
}
