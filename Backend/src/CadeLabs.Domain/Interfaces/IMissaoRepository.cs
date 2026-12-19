using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Interfaces;

public interface IMissaoRepository
{
    Task<Missao?> GetByIdAsync(Guid id, CancellationToken ct);
    /// <summary>Mais recentes primeiro; filtros nulos não filtram.</summary>
    Task<IReadOnlyList<Missao>> ListAsync(Guid? inspectorId, EstadoMissao? estado, TipoMissao? tipo, Guid? parcelaId, int limite,
        CancellationToken ct);
    Task AddAsync(Missao missao, CancellationToken ct);
    /// <summary>A9: a missão mais recente de um caso (não cancelada primeiro).</summary>
    Task<Missao?> GetPorCasoAsync(Guid casoId, CancellationToken ct) => Task.FromResult<Missao?>(null);
    /// <summary>A missão de vistoria de uma proposta: a não cancelada, ou então a cancelada mais recente.</summary>
    Task<Missao?> GetPorPropostaAsync(Guid propostaId, CancellationToken ct);
    /// <summary>Missões não canceladas destas propostas (no máximo uma por proposta).</summary>
    Task<IReadOnlyList<Missao>> ListPorPropostasAsync(IReadOnlyCollection<Guid> propostaIds, CancellationToken ct);
}
