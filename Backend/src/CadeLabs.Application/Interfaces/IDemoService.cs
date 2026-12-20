using CadeLabs.Application.DTOs.Response;

namespace CadeLabs.Application.Interfaces;

public interface IDemoService
{
    Task<DemoRemocaoResponse> RemoverAsync(CancellationToken ct);
    /// <summary>Apólices [DEMO] nas províncias do piloto com culturas à venda (Huíla e Cuanza-Sul), emitidas pelo fluxo real.</summary>
    Task<DemoCarteiraResponse> CriarCarteiraAsync(CancellationToken ct);
}
