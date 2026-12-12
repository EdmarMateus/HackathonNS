using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Interfaces;

public record CasoResumo(Caso Caso, string AgricultorNome, string? NumeroApolice);

public interface ICasoRepository
{
    /// <summary>Com tracking.</summary>
    Task<Caso?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<CasoResumo?> GetResumoAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<CasoResumo>> ListAsync(EstadoCaso? estado, TipoCaso? tipo, PrioridadeCaso? prioridade, Guid? agricultorId, CancellationToken ct);
    /// <summary>Casos não concluídos de uma apólice (com tracking).</summary>
    Task<IReadOnlyList<Caso>> ListAbertosByApoliceAsync(Guid apoliceId, CancellationToken ct);
    Task<IReadOnlyList<CasoEvento>> ListEventosAsync(Guid casoId, CancellationToken ct);
    Task<IReadOnlyDictionary<TipoCaso, int>> CountAbertosPorTipoAsync(CancellationToken ct);
    /// <summary>Próximo número sequencial (considera também casos ainda por gravar neste pedido).</summary>
    Task<int> ProximaSequenciaAsync(CancellationToken ct);
    Task AddAsync(Caso caso, CancellationToken ct);
    Task AddEventoAsync(CasoEvento evento, CancellationToken ct);
}
