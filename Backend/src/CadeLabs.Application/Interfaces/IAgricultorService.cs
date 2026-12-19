using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;

namespace CadeLabs.Application.Interfaces;

public interface IAgricultorService
{
    Task<AgricultorResponse> CreateAsync(CreateAgricultorRequest request, CancellationToken ct);
    Task<AgricultorResponse> GetByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<AgricultorResponse>> ListAsync(CancellationToken ct);
    Task<ContaPagamentoResponse> GetContaAsync(Guid id, CancellationToken ct);
    Task<ContaPagamentoResponse> DefinirContaAsync(Guid id, DefinirContaPagamentoRequest request, CancellationToken ct);
}