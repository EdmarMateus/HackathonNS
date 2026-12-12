using CadeLabs.Application.DTOs.Response;

namespace CadeLabs.Application.Interfaces;

public interface IAcompanhamentoService
{
    Task<AcompanhamentoResponse> GetAsync(Guid apoliceId, CancellationToken ct);
}
