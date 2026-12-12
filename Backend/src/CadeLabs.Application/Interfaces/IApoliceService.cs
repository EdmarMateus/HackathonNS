using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;

namespace CadeLabs.Application.Interfaces;

public interface IApoliceService
{
    Task<ApoliceResponse> CreateAsync(CreateApoliceRequest request, CancellationToken ct);
    Task<ApoliceResponse> PagarSimuladoAsync(Guid id, CancellationToken ct);
    Task<IndemnizacaoResponse> PagarIndemnizacaoSimuladaAsync(Guid id, CancellationToken ct);
    Task<ApoliceResponse> GetByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<ApoliceResponse>> ListAsync(Guid? agricultorId, CancellationToken ct);
}
