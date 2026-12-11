using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;

namespace CadeLabs.Application.Interfaces;

public interface ICotacaoService
{
    Task<CotacaoResponse> CreateAsync(CreateCotacaoRequest request, CancellationToken ct);
}
