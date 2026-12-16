using CadeLabs.Application.Models;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.ValueObjects;

namespace CadeLabs.Application.Interfaces;

public interface IFonteChuvaService
{
    /// <summary>
    /// Fonte de chuva de uma lavra (não grava nada): estação mais próxima se estiver a ≤ <paramref name="raioMaximoKm"/>,
    /// senão a célula CHIRPS que contém a lavra. Nulo se não houver nenhuma (grelha desligada ou fora de Angola).
    /// </summary>
    Task<FonteChuva?> EscolherAsync(Localizacao localizacao, decimal raioMaximoKm, CancellationToken ct);

    /// <summary>Garante que a fonte existe na BD (cria a célula da grelha se for nova) e devolve-a. Não grava (SaveChanges fica com quem chama).</summary>
    Task<EstacaoMeteorologica> GarantirAsync(FonteChuva fonte, CancellationToken ct);

    /// <summary>Célula da grelha por código ou coordenadas ("CHIRPS:-14.925:13.475"); cria-a se for nova.</summary>
    Task<EstacaoMeteorologica> GarantirCelulaAsync(string id, Provincia? provincia, CancellationToken ct);

    /// <summary>Local de observação (pêntadas, climatologia, consenso) da estação ou célula ligada a uma apólice. Nulo se não houver.</summary>
    Task<LocalObservacao?> LocalDeObservacaoAsync(Guid estacaoId, CancellationToken ct);
}
