using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;

namespace CadeLabs.Application.Interfaces;

public interface IApoliceService
{
    Task<IReadOnlyList<EndossoResponse>> ListEndossosAsync(Guid id, CancellationToken ct);
    Task<EndossoResponse> CriarEndossoAsync(Guid id, CriarEndossoRequest request, CancellationToken ct);
    Task<IndemnizacaoResponse> PagarIndemnizacaoSimuladaAsync(Guid id, CancellationToken ct);
    Task<ApoliceResponse> GetByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<ApoliceResponse>> ListAsync(Guid? agricultorId, CancellationToken ct);
}
