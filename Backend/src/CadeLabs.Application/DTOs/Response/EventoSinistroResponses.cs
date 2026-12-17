using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

public record DecisaoOperadorResponse(bool Aprovar, string Motivo, string Operador, EstadoEventoSinistro EstadoAntes,
    EstadoEventoSinistro EstadoDepois, DateTime DecididoEm);

public record EventoSinistroResponse(
    Guid Id,
    Guid ApoliceId,
    DateOnly JanelaInicio,
    DateOnly JanelaFim,
    int VersaoRegra,
    string ChaveIdempotencia,
    EstadoEventoSinistro Estado,
    string EstadoNome,
    string Fonte,
    string? FonteVersao,
    DateOnly? MedidoEm,
    decimal ChuvaMm,
    decimal NormalMm,
    int? Nivel,
    decimal ValorCalculado,
    bool Limitrofe,
    IReadOnlyList<string> Passos,
    IReadOnlyList<string> Motivos,
    IReadOnlyList<DecisaoOperadorResponse> Decisoes,
    DateTime? PagoEm,
    string? ReferenciaPagamento,
    bool Duplicado = false)
{
    /// <summary>Referência legível (A1): PROP-AAAA-NNNN, AGP-AAAA-NNNNN, EVT-NNN, PR-NNNN, PAY-NNN, MS-NNN.</summary>
    public string? Referencia { get; init; }
    public IReadOnlyList<string> Avisos { get; init; } = [];
    /// <summary>Ordem de pagamento emitida (simulação); só é "recebido" quando PagoEm estiver preenchido.</summary>
    public DateTime? OrdemPagamentoEm { get; init; }
    /// <summary>"manual" (chuva e normal do pedido) ou "pentadas" (pêntadas + climatologia + consenso).</summary>
    public string OrigemDados { get; init; } = "manual";
    /// <summary>Fecho T7: o que o utilizador actual pode fazer agora (por estado, perfil e propriedade).</summary>
    public IReadOnlyList<AccaoDisponivelResponse> ProximasAccoes { get; init; } = [];
}

/// <summary>Recálculo a partir das entradas guardadas: tem de dar o mesmo valor.</summary>
public record RecalculoEventoResponse(Guid EventoId, decimal ValorGuardado, decimal ValorRecalculado, bool Igual,
    EstadoEventoSinistro EstadoRecalculado, IReadOnlyList<string> Passos);
