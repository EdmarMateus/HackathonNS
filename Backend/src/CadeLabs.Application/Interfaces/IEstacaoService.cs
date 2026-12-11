using CadeLabs.Application.DTOs.Response;

namespace CadeLabs.Application.Interfaces;

public interface IEstacaoService
{
    Task<IReadOnlyList<EstacaoResponse>> ListAsync(CancellationToken ct);
}
