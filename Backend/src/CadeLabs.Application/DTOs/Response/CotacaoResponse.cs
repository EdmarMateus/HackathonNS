namespace CadeLabs.Application.DTOs.Response;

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
    string AvisoRiscoBase);
