using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Interfaces;

public interface IFonteDadosService
{
    Task<IReadOnlyList<FonteResponse>> ListAsync(CancellationToken ct);
    Task<FonteResponse> AlterarEstadoAsync(Guid id, AlterarEstadoFonteRequest request, CancellationToken ct);
    Task<IReadOnlyList<AtribuicaoFonteResponse>> ListAtribuicoesAsync(RegiaoClimatica? regiao, Provincia? provincia, CancellationToken ct);
    /// <summary>Muda o papel de uma fonte numa província. Motivo obrigatório; regista antes e depois na auditoria.</summary>
    Task<AtribuicaoFonteResponse> AlterarPapelAtribuicaoAsync(Guid id, AlterarPapelAtribuicaoRequest request, CancellationToken ct);
    /// <summary>Compara duas fontes por pêntada nos locais da região: mm das duas, diferença, viés médio e correlação.</summary>
    Task<ComparacaoFontesResponse> CompararAsync(Guid fonteId, Guid contraFonteId, RegiaoClimatica regiao, DateOnly inicio, DateOnly fim, CancellationToken ct);
    /// <summary>Fonte nova (ex.: entregue no evento): Quarentena, papel Sombra, adaptador ImportadorFicheiro. Auditada.</summary>
    Task<FonteResponse> CriarAsync(CriarFonteRequest request, CancellationToken ct);
    /// <summary>Corre a comparação e grava o resultado como MargemErroFonte (estado Proposta). É esta linha que o gate lê.</summary>
    Task<MargemErroFonteResponse> CalcularMargemAsync(Guid fonteId, Guid contraFonteId, RegiaoClimatica regiao, DateOnly inicio, DateOnly fim, CancellationToken ct);
    Task<IReadOnlyList<MargemErroFonteResponse>> ListMargensAsync(Guid fonteId, CancellationToken ct);
}
