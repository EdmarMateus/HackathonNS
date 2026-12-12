using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Interfaces;

public interface ICasoService
{
    Task<CasoDetalheResponse> CriarAsync(CreateCasoRequest request, CancellationToken ct);
    Task<IReadOnlyList<CasoResumoResponse>> ListAsync(EstadoCaso? estado, TipoCaso? tipo, PrioridadeCaso? prioridade, Guid? agricultorId, CancellationToken ct);
    Task<CasoDetalheResponse> GetAsync(Guid id, CancellationToken ct);
    Task<CasoDetalheResponse> AdicionarMensagemAsync(Guid id, MensagemCasoRequest request, CancellationToken ct);
    Task<CasoDetalheResponse> DecidirAsync(Guid id, DecisaoCasoRequest request, CancellationToken ct);
}
