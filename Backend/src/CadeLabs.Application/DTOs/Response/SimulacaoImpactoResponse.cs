namespace CadeLabs.Application.DTOs.Response;

public record SimulacaoImpactoResponse(
    bool Valido,
    IReadOnlyList<string> Erros,
    PremioExemploResponse? PremioExemplo,
    IReadOnlyList<ImpactoApoliceResponse> ImpactoApolices,
    ResumoImpactoResponse? Resumo,
    string Aviso);

public record PremioExemploResponse(decimal Hectares, decimal Capital, ValoresPremioResponse Actual, ValoresPremioResponse Proposto, decimal CapitalProposto);

public record ValoresPremioResponse(decimal Puro, decimal Margem, decimal Imposto, decimal Total);

/// <param name="ValorActual">Soma das fases decididas com os parâmetros actuais (0 se nenhuma fechou).</param>
/// <param name="ValorProposto">O mesmo com os parâmetros propostos.</param>
public record ImpactoApoliceResponse(
    Guid ApoliceId,
    string Numero,
    string Agricultor,
    string EstadoApolice,
    IReadOnlyList<AcumuladoFaseResponse> AcumuladoPorFase,
    decimal ValorActual,
    decimal ValorProposto,
    decimal Variacao);

public record AcumuladoFaseResponse(string Fase, decimal AcumuladoMm, int DiasComDados, int DiasJanela, string EstadoActual, string EstadoProposto);

public record ResumoImpactoResponse(int Apolices, decimal TotalActual, decimal TotalProposto, decimal Variacao);
