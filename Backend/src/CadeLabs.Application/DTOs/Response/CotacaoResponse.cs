using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

/// <param name="Estacao">Estação ou célula já registada (campo antigo). Ver <paramref name="FonteChuva"/>.</param>
/// <param name="DistanciaEstacaoKm">Distância à fonte de chuva (estação ou centro da célula).</param>
/// <param name="ParcelaCulturaId">Cultura da parcela que se segura (consórcio); nulo em parcelas antigas sem culturas registadas.</param>
/// <param name="AreaSeguradaHa">Área da parcela × percentagem da cultura.</param>
public record CotacaoResponse(
    bool Elegivel,
    IReadOnlyList<string> MotivosRecusa,
    Guid ParcelaId,
    DateOnly DataSementeira,
    DateOnly DataAdesao,
    DateOnly? PrazoAdesaoAte,
    ProdutoResumoResponse? Produto,
    EstacaoResponse? Estacao,
    double? DistanciaEstacaoKm,
    decimal Capital,
    string? CapitalExplicacao,
    PremioResponse? Premio,
    IReadOnlyList<FaseCotacaoResponse> Fases,
    string AvisoRiscoBase,
    FonteChuvaResponse? FonteChuva = null,
    RegiaoResponse? Regiao = null,
    Cultura? Cultura = null,
    string? CulturaNome = null,
    Guid? ParcelaCulturaId = null,
    decimal PercentagemArea = 100m,
    decimal AreaSeguradaHa = 0m,
    AreaResponse? AreaSegurada = null,
    string? Campanha = null)
{
    /// <summary>Avisos PARAMETRO_ILUSTRATIVO: parâmetros usados que ainda não são Oficial nem Calibrado.</summary>
    public IReadOnlyList<string> Avisos { get; init; } = [];
}
