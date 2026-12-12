namespace CadeLabs.Application.DTOs.Response;

/// <summary>Tudo o que explica a decisão de uma apólice: fases, chuva, cálculo e indemnização.</summary>
public record AcompanhamentoResponse(
    ApoliceResponse Apolice,
    EstacaoResponse? Estacao,
    IReadOnlyList<AvaliacaoFaseResponse> Fases,
    IndemnizacaoResponse? Indemnizacao);
