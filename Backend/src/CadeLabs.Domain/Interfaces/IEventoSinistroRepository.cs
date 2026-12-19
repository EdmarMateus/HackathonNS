using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Interfaces;

public interface IEventoSinistroRepository
{
    Task<EventoSinistro?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<EventoSinistro?> GetByChaveAsync(string chave, CancellationToken ct);
    Task<IReadOnlyList<EventoSinistro>> ListAsync(Guid? apoliceId, EstadoEventoSinistro? estado, int limit, CancellationToken ct);
    /// <summary>Indemnizações já aprovadas ou pagas na apólice, por tipo de evento (sem as que o Gestor rejeitou pagar).</summary>
    Task<(decimal Seca, decimal Excesso)> JaPagoAsync(Guid apoliceId, CancellationToken ct);
    Task<IReadOnlyList<EventoSinistro>> ListRiscoBaseAsync(int limit, CancellationToken ct);
    Task AddDuplicadoAsync(PedidoDuplicado duplicado, CancellationToken ct);
    Task<IReadOnlyList<PedidoDuplicado>> ListDuplicadosAsync(int limit, CancellationToken ct);
    Task AddAsync(EventoSinistro evento, CancellationToken ct);
    Task AddDecisaoAsync(DecisaoOperador decisao, CancellationToken ct);
    Task<IReadOnlyList<DecisaoOperador>> ListDecisoesAsync(Guid eventoId, CancellationToken ct);
}
