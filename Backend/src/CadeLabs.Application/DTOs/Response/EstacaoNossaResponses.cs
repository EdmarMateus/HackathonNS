using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

public record EstacaoNossaResponse(Guid Id, string Codigo, double Latitude, double Longitude, double? Altitude, Provincia? Provincia,
    RegiaoClimatica? Regiao, EstadoLocalObservacao Estado, string EstadoNome, Guid? FundidaEmId, string? MotivoEstado);

public record ValorSerieNossaResponse(Guid FonteDadosId, DateOnly Inicio, DateOnly Fim, Granularidade Granularidade, decimal? Milimetros,
    QualidadeObservacao Qualidade);

/// <summary>Qualidade da série numa janela: contagens por qualidade e completude (dias com valor / dias da janela).</summary>
public record QualidadeEstacaoResponse(Guid Id, DateOnly De, DateOnly Ate, int DiasJanela, int DiasComValor, decimal CompletudePct,
    IReadOnlyDictionary<QualidadeObservacao, int> PorQualidade, int Suspeitos, DateOnly? Primeira, DateOnly? Ultima, string Nota)
{
    // Fecho dos dados (D3): campos novos, a forma anterior mantém-se.
    /// <summary>Contagens por estado de qualidade (Valida, Suspeita, Rejeitada) na janela.</summary>
    public IReadOnlyDictionary<EstadoQualidadeObservacao, int> PorEstadoQualidade { get; init; } = new Dictionary<EstadoQualidadeObservacao, int>();
    /// <summary>Estação virtual (série estimada, não medida).</summary>
    public bool Virtual { get; init; }
    /// <summary>Saúde actual (completude e frescura) por fonte com dados nesta estação.</summary>
    public IReadOnlyList<SaudeLocalResponse> Saude { get; init; } = [];
}
