using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Request;

/// <summary>A6: pagamento simulado do prémio pelo Cliente (ou staff). Método por omissão: MulticaixaExpress.</summary>
public record SimularPagamentoRequest(MetodoPagamento? Metodo);

/// <summary>A7: rejeição de um pagamento de indemnização (motivo com pelo menos 5 caracteres).</summary>
public record RejeitarPagamentoRequest(string? Motivo);

/// <summary>A9: edição de um caso em Rascunho (só o agricultor dono).</summary>
public record UpdateCasoRequest(string? Assunto, string? Descricao, AssuntoCaso? AssuntoCodigo, Guid? ApoliceId);

/// <summary>A9: triagem (Gestor, Operador).</summary>
public record TriagemCasoRequest(string? Classificacao, PrioridadeCaso? Prioridade, string? Nota);

/// <summary>A9: atribuir uma missão de campo a partir do caso (Gestor, Operador).</summary>
public record AtribuirMissaoCasoRequest(Guid InspectorId, string? Objectivo, DateOnly Prazo, Guid? ParcelaId);
