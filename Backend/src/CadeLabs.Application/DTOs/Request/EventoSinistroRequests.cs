using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Request;

/// <summary>
/// Gera o evento de uma janela de uma apólice. Sem ChuvaMm e NormalMm: lidas das pêntadas da estação/célula da apólice, da
/// climatologia e do consenso (Consenso, ChuvaConfirmacaoMm e Fonte do pedido são ignorados); se faltar dado, SEM_DADOS_NA_JANELA.
/// Com as duas: valores da demonstração, marcados "manual" na evidência (OrigemDados).
/// </summary>
public record GerarEventoRequest(
    Guid ApoliceId,
    DateOnly JanelaInicio,
    DateOnly JanelaFim,
    decimal? ChuvaMm,
    decimal? NormalMm,
    string? Fonte,
    EstadoConsensoJanela Consenso = EstadoConsensoJanela.Concordante,
    decimal? ChuvaConfirmacaoMm = null,
    string? FonteVersao = null,
    DateOnly? MedidoEm = null,
    string? MotivoSuspensao = null);

/// <summary>Decisão do Operador: aprovar ou rejeitar, sempre com motivo.</summary>
public record DecisaoEventoRequest(bool Aprovar, string Motivo);
