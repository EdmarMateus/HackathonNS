using CadeLabs.Application.DTOs.Response;

namespace CadeLabs.Application.Interfaces;

public interface IPainelService
{
    Task<PainelResumoResponse> GetResumoAsync(CancellationToken ct);
    /// <summary>A2: resumo com os agregados novos, com filtros opcionais.</summary>
    Task<PainelResumoResponse> GetResumoAsync(FiltroPainel filtro, CancellationToken ct);
    Task<EvolucaoPainelResponse> GetEvolucaoAsync(FiltroPainel filtro, int meses, CancellationToken ct);
    Task<DistribuicaoPainelResponse> GetDistribuicaoAsync(FiltroPainel filtro, CancellationToken ct);
    Task<IndicadoresResponse> GetIndicadoresAsync(Domain.Enums.Provincia? provincia, CancellationToken ct);
}
