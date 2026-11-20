using CadeLabs.Domain.Entities;

namespace CadeLabs.Application.Interfaces;

public interface IAgricultorRepository
{
    Task AdicionarAsync(Agricultor agricultor, CancellationToken cancellationToken);
    Task<Agricultor?> ObterAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<Agricultor>> ListarAsync(int deslocamento, int limite, CancellationToken cancellationToken);
    Task<Agricultor?> ActualizarAsync(Guid id, string nome, string telefone, string? email, CancellationToken cancellationToken);
    Task<bool> ExcluirAsync(Guid id, CancellationToken cancellationToken);
}
