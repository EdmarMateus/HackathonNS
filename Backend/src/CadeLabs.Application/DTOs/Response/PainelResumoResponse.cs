namespace CadeLabs.Application.DTOs.Response;

public record PainelResumoResponse(
    IReadOnlyDictionary<string, int> ApolicesPorEstado,
    int TotalApolices,
    IReadOnlyList<EventoResponse> UltimosEventos,
    IReadOnlyList<DecisaoResumoResponse> UltimasDecisoes,
    decimal TotalCalculado,
    decimal TotalPagoSimulado);

public record DecisaoResumoResponse(
    Guid ApoliceId,
    string NumeroApolice,
    string Estado,
    decimal Valor,
    string Explicacao,
    DateTime CalculadaEm);
