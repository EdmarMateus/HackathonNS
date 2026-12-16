using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

public record EstacaoNossaResponse(Guid Id, string Codigo, double Latitude, double Longitude, double? Altitude, Provincia? Provincia,
    RegiaoClimatica? Regiao, EstadoLocalObservacao Estado, string EstadoNome, Guid? FundidaEmId, string? MotivoEstado);

public record ValorSerieNossaResponse(Guid FonteDadosId, DateOnly Inicio, DateOnly Fim, Granularidade Granularidade, decimal? Milimetros,
    QualidadeObservacao Qualidade);

/// <summary>Qualidade da série numa janela: contagens por qualidade e completude (dias com valor / dias da janela).</summary>
public record QualidadeEstacaoResponse(Guid Id, DateOnly De, DateOnly Ate, int DiasJanela, int DiasComValor, decimal CompletudePct,
    IReadOnlyDictionary<QualidadeObservacao, int> PorQualidade, int Suspeitos, DateOnly? Primeira, DateOnly? Ultima, string Nota);
