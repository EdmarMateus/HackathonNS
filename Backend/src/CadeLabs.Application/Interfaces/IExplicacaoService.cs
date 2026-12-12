using CadeLabs.Application.DTOs.Response;

namespace CadeLabs.Application.Interfaces;

public interface IExplicacaoService
{
    Task<ExplicacaoResponse> GetAsync(Guid apoliceId, CancellationToken ct);
}
