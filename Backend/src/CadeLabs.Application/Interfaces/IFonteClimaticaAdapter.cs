using CadeLabs.Application.Models;
using CadeLabs.Domain.Entities;

namespace CadeLabs.Application.Interfaces;

/// <summary>
/// Traduz uma fonte de chuva para o contrato observacao_v1. Uma fonte nova (CHIRPS, IMERG, TAMSAT, ERA5)
/// é um adaptador novo mais configuração; os services só conhecem esta interface.
/// </summary>
public interface IFonteClimaticaAdapter
{
    /// <summary>Observações do local cujo período cai dentro de [inicio, fim].</summary>
    Task<IReadOnlyList<ObservacaoV1>> ObterObservacoesAsync(LocalObservacao local, DateOnly inicio, DateOnly fim, CancellationToken ct);
}
