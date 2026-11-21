using CadeLabs.Application.Dtos.Requests;
using CadeLabs.Application.Dtos.Responses;

namespace CadeLabs.Application.Interfaces;

public interface IAgricultorService
{
    Task<AgricultorResposta> CriarAsync(CriarAgricultorPedido pedido, CancellationToken cancellationToken);
    Task<AgricultorResposta?> ObterAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<AgricultorResposta>> ListarAsync(int deslocamento, int limite, CancellationToken cancellationToken);
    Task<AgricultorResposta?> ActualizarAsync(Guid id, ActualizarAgricultorPedido pedido, CancellationToken cancellationToken);
    Task<bool> ExcluirAsync(Guid id, CancellationToken cancellationToken);
}
