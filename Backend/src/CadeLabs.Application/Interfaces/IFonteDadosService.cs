using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Interfaces;

public interface IFonteDadosService
{
    Task<IReadOnlyList<FonteResponse>> ListAsync(CancellationToken ct);
    Task<FonteResponse> AlterarEstadoAsync(Guid id, AlterarEstadoFonteRequest request, CancellationToken ct);
    Task<IReadOnlyList<AtribuicaoFonteResponse>> ListAtribuicoesAsync(RegiaoClimatica? regiao, Provincia? provincia, CancellationToken ct);
}
