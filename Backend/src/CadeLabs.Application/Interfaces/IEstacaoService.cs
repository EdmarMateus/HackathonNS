using CadeLabs.Application.DTOs.Response;

namespace CadeLabs.Application.Interfaces;

public interface IEstacaoService
{
    Task<IReadOnlyList<EstacaoResponse>> ListAsync(CancellationToken ct);
    /// <summary>Leituras diárias entre <paramref name="de"/> e <paramref name="ate"/> (por omissão, os últimos 60 dias; máximo 366).</summary>
    Task<IReadOnlyList<LeituraResponse>> ListObservacoesAsync(Guid id, DateOnly? de, DateOnly? ate, CancellationToken ct);
}
