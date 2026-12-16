using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Interfaces;

public interface IEventoSinistroRepository
{
    Task<EventoSinistro?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<EventoSinistro?> GetByChaveAsync(string chave, CancellationToken ct);
    Task<IReadOnlyList<EventoSinistro>> ListAsync(Guid? apoliceId, EstadoEventoSinistro? estado, int limit, CancellationToken ct);
    /// <summary>Soma dos valores já comprometidos na apólice (Confirmado, EmRevisao, Aprovado, Pago).</summary>
    Task<decimal> ComprometidoAsync(Guid apoliceId, CancellationToken ct);
    Task AddAsync(EventoSinistro evento, CancellationToken ct);
    Task AddDecisaoAsync(DecisaoOperador decisao, CancellationToken ct);
    Task<IReadOnlyList<DecisaoOperador>> ListDecisoesAsync(Guid eventoId, CancellationToken ct);
}
