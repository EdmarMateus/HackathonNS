using CadeLabs.Application.DTOs.Response;

namespace CadeLabs.Application.Interfaces;

public interface IDemoService
{
    Task<DemoRemocaoResponse> RemoverAsync(CancellationToken ct);
    /// <summary>Apólices [DEMO] nas 3 províncias do piloto, emitidas pelo fluxo real.</summary>
    Task<DemoCarteiraResponse> CriarCarteiraAsync(CancellationToken ct);
}
