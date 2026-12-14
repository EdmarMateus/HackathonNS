using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Interfaces;

public interface IEventoRecebidoRepository
{
    Task<EventoRecebido?> GetAsync(OrigemDados fonte, TipoEvento tipo, string descricao, CancellationToken ct);
    Task<IReadOnlyList<EventoRecebido>> ListRecentesAsync(int limite, CancellationToken ct);
    Task<IReadOnlyList<EventoRecebido>> ListAsync(OrigemDados fonte, TipoEvento tipo, Provincia provincia, DateTime desde, CancellationToken ct);
    /// <summary>Eventos (chuva e alertas) de uma província desde uma data, mais recentes primeiro.</summary>
    Task<IReadOnlyList<EventoRecebido>> ListByProvinciaAsync(Provincia provincia, DateTime desde, int limite, CancellationToken ct);
    Task AddAsync(EventoRecebido evento, CancellationToken ct);
}
