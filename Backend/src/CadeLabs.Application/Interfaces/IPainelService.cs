using CadeLabs.Application.DTOs.Response;

namespace CadeLabs.Application.Interfaces;

public interface IPainelService
{
    Task<PainelResumoResponse> GetResumoAsync(CancellationToken ct);
    Task<IndicadoresResponse> GetIndicadoresAsync(Domain.Enums.Provincia? provincia, CancellationToken ct);
}
