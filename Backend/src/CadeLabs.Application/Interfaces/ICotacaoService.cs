using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;

namespace CadeLabs.Application.Interfaces;

public interface ICotacaoService
{
    Task<CotacaoResponse> CreateAsync(CreateCotacaoRequest request, CancellationToken ct);
    /// <summary>Igual a CreateAsync, mas devolve também a fonte de chuva e a cultura escolhidas (para a apólice).</summary>
    Task<Services.CotacaoInterna> CotarAsync(CreateCotacaoRequest request, CancellationToken ct);
}
