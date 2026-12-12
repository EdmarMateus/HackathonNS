using CadeLabs.Application.DTOs.Response;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Interfaces;

public interface IIndemnizacaoService
{
    Task<IReadOnlyList<IndemnizacaoListaResponse>> ListAsync(EstadoIndemnizacao? estado, Guid? apoliceId, Guid? agricultorId, CancellationToken ct);
    Task<IndemnizacaoListaResponse> AutorizarAsync(Guid id, CancellationToken ct);
    Task<IndemnizacaoListaResponse> ConfirmarPagamentoSimuladoAsync(Guid id, CancellationToken ct);
    /// <summary>Usado pelas decisões de casos (sem gravar; quem chama grava).</summary>
    Task SuspenderAsync(Guid id, string motivo, CancellationToken ct);
    Task RetomarAsync(Guid id, CancellationToken ct);
    /// <summary>Endpoints directos (funcionário): suspendem/retomam e gravam.</summary>
    Task<IndemnizacaoListaResponse> SuspenderEGravarAsync(Guid id, string? motivo, CancellationToken ct);
    Task<IndemnizacaoListaResponse> RetomarEGravarAsync(Guid id, CancellationToken ct);
}
