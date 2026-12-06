using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;

namespace CadeLabs.Application.Interfaces;

public interface IParcelaService
{
    Task<ParcelaResponse> CreateAsync(CreateParcelaRequest request, CancellationToken ct);
    Task<ParcelaResponse> GetByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<ParcelaResponse>> ListAsync(Guid? fazendaId, CancellationToken ct);
}
