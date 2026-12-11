using CadeLabs.Application.DTOs.Response;

namespace CadeLabs.Application.Interfaces;

public interface IProdutoService
{
    Task<IReadOnlyList<ProdutoResponse>> ListAsync(CancellationToken ct);
}
