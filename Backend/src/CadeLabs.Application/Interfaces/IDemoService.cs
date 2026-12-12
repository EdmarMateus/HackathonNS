using CadeLabs.Application.Demo;
using CadeLabs.Application.DTOs.Response;

namespace CadeLabs.Application.Interfaces;

public interface IDemoService
{
    Task<DemoCenarioResponse> CriarCenarioAsync(CenarioDemo cenario, VarianteRecusa? variante, CancellationToken ct);
    Task<DemoAvancarResponse> AvancarAsync(CenarioDemo cenario, CancellationToken ct);
    Task<DemoRemocaoResponse> RemoverAsync(CancellationToken ct);
    /// <summary>≈12 apólices [DEMO] em 5 províncias, com estados e chuvas variados (para os indicadores).</summary>
    Task<DemoCarteiraResponse> CriarCarteiraAsync(CancellationToken ct);
}
