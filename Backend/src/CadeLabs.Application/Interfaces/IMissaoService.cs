using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Interfaces;

public interface IMissaoService
{
    /// <param name="propostaId">Só para a vistoria de uma proposta (VistoriaPropostaService).</param>
    Task<MissaoResponse> CriarAsync(CriarMissaoRequest request, CancellationToken ct, Guid? propostaId = null);
    /// <summary>Gestor e Operador vêem todas; o Inspector só as suas (o filtro inspectorId é ignorado para ele).</summary>
    Task<IReadOnlyList<MissaoResponse>> ListAsync(Guid? inspectorId, EstadoMissao? estado, TipoMissao? tipo, Guid? parcelaId, CancellationToken ct);
    Task<MissaoResponse> GetAsync(Guid id, CancellationToken ct);
    Task<MissaoResponse> IniciarAsync(Guid id, CancellationToken ct);
    Task<MissaoResponse> RelatorioAsync(Guid id, RelatorioMissaoRequest request, CancellationToken ct);
    Task<MissaoResponse> CancelarAsync(Guid id, CancelarMissaoRequest request, CancellationToken ct);
}
