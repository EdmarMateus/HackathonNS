using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;

namespace CadeLabs.Application.Interfaces;

public interface IProdutoService
{
    /// <summary>Por omissão só as versões activas (uma por cultura); com <paramref name="incluirInactivas"/> todas.</summary>
    Task<IReadOnlyList<ProdutoResponse>> ListAsync(bool incluirInactivas, CancellationToken ct);
    Task<IReadOnlyList<ProdutoResponse>> ListVersoesAsync(Guid id, CancellationToken ct);
    Task<SimulacaoImpactoResponse> SimularImpactoAsync(Guid id, ParametrosProdutoRequest request, CancellationToken ct);
    Task<ProdutoResponse> CriarVersaoAsync(Guid id, NovaVersaoProdutoRequest request, CancellationToken ct);
}
