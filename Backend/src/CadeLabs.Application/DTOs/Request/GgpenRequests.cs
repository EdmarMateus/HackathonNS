using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Request;

/// <param name="Indice">"NDVI" (o único aceite por agora).</param>
/// <param name="Valor">Entre -1 e 1.</param>
/// <param name="ResolucaoMetros">Resolução espacial do produto (ex.: 10, 250).</param>
public record IndiceVegetacaoItem(string IdExterno, string Indice, DateOnly Data, decimal Valor, decimal? Anomalia, int ResolucaoMetros,
    Provincia? Provincia, Guid? ParcelaId);

public record IndicesVegetacaoRequest(IReadOnlyList<IndiceVegetacaoItem> Itens);

/// <summary>Área agrícola delimitada (rectângulo envolvente em graus decimais) e a classe de uso do solo.</summary>
public record AreaAgricolaItem(string IdExterno, string Nome, Provincia Provincia, string UsoSolo,
    double LatitudeMin, double LatitudeMax, double LongitudeMin, double LongitudeMax);

public record AreasAgricolasRequest(IReadOnlyList<AreaAgricolaItem> Itens);
