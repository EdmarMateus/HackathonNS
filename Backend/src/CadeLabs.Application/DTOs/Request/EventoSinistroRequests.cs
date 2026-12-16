using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Request;

/// <summary>
/// Gera o evento de uma janela de uma apólice. A chuva vem do consenso das fontes (ChuvaMm = fonte decisora; ChuvaConfirmacaoMm =
/// fonte de confirmação, opcional). TODO(P6): ler a chuva e a normal das pêntadas e da climatologia em vez de as receber.
/// </summary>
public record GerarEventoRequest(
    Guid ApoliceId,
    DateOnly JanelaInicio,
    DateOnly JanelaFim,
    decimal ChuvaMm,
    decimal NormalMm,
    string Fonte,
    EstadoConsensoJanela Consenso = EstadoConsensoJanela.Concordante,
    decimal? ChuvaConfirmacaoMm = null,
    string? FonteVersao = null,
    DateOnly? MedidoEm = null,
    string? MotivoSuspensao = null);

/// <summary>Decisão do Operador: aprovar ou rejeitar, sempre com motivo.</summary>
public record DecisaoEventoRequest(bool Aprovar, string Motivo);
