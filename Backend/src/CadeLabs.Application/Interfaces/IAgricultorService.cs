using CadeLabs.Application.Dtos;

namespace CadeLabs.Application.Interfaces;

public interface IAgricultorService
{
    Task<AgricultorResposta> CriarAsync(CriarAgricultorPedido pedido, CancellationToken cancellationToken);
    Task<AgricultorResposta?> ObterAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<AgricultorResposta>> ListarAsync(int deslocamento, int limite, CancellationToken cancellationToken);
}
