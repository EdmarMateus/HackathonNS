using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;

namespace CadeLabs.Application.Interfaces;

public interface IParcelaService
{
    Task<ParcelaResponse> CreateAsync(CreateParcelaRequest request, CancellationToken ct);
    Task<ParcelaResponse> UpdateAsync(Guid id, UpdateParcelaRequest request, CancellationToken ct);
    /// <summary>Grava o ponto ou o polígono desenhado no mapa, com a área medida.</summary>
    Task<ParcelaResponse> DefinirGeometriaAsync(Guid id, DefinirGeometriaRequest request, CancellationToken ct);
    /// <summary>Substitui as culturas da parcela numa campanha (consórcio).</summary>
    Task<ParcelaResponse> DefinirCulturasAsync(Guid id, DefinirCulturasRequest request, CancellationToken ct);
    Task<IReadOnlyList<ParcelaCulturaResponse>> ListCulturasAsync(Guid id, string? campanha, CancellationToken ct);
    Task<ParcelaResponse> GetByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<ParcelaResponse>> ListAsync(Guid? fazendaId, CancellationToken ct);
}
