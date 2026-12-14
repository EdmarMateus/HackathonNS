using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;

namespace CadeLabs.Application.Interfaces;

public interface IFazendaService
{
    Task<FazendaResponse> CreateAsync(CreateFazendaRequest request, CancellationToken ct);
    Task<FazendaResponse> UpdateAsync(Guid id, UpdateFazendaRequest request, CancellationToken ct);
    Task<FazendaResponse> GetByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<FazendaResponse>> ListAsync(Guid? agricultorId, CancellationToken ct);
}
