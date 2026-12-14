using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Interfaces;

public interface ITrabalhoRepository
{
    /// <summary>Com tracking (o motor actualiza estado e progresso).</summary>
    Task<TrabalhoSegundoPlano?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<TrabalhoSegundoPlano?> GetByChaveAsync(string chave, CancellationToken ct);
    /// <summary>Prontos a correr: Pendentes com a próxima tentativa vencida, ou EmCurso com a posse expirada (worker morto).</summary>
    Task<IReadOnlyList<TrabalhoSegundoPlano>> ListProntosAsync(DateTime agora, int maximo, CancellationToken ct);
    /// <summary>Página por cursor (CreatedAt desc, Id desc), sem tracking.</summary>
    Task<IReadOnlyList<TrabalhoSegundoPlano>> ListAsync(EstadoTrabalho? estado, DateTime? antesDe, Guid? antesDeId, int limite, CancellationToken ct);
    Task AddAsync(TrabalhoSegundoPlano trabalho, CancellationToken ct);
    /// <summary>Grava as alterações ao trabalho. False se outro worker o alterou entretanto (concorrência).</summary>
    Task<bool> TentarGravarAsync(TrabalhoSegundoPlano trabalho, CancellationToken ct);
}
