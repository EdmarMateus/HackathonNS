using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Request;

/// <summary>Alteração de um parâmetro actuarial: sobe a versão e fica na auditoria. Campos omitidos ficam como estão.</summary>
public record AlterarParametroRequest(decimal? Valor, EstadoParametro? Estado, string? Justificacao, string? Origem, string? AprovadoPor,
    string? ReferenciaDocumento, DateOnly? ValidoDe, DateOnly? ValidoAte, string? Motivo,
    OrigemParametro? OrigemTipo = null, string? Metodo = null, DateOnly? PeriodoInicio = null, DateOnly? PeriodoFim = null,
    decimal? IncertezaMin = null, decimal? IncertezaMax = null);

/// <summary>Novo valor de uma regra comercial.</summary>
/// <param name="Versao">Versão que a pessoa tinha à frente: se entretanto mudou, recusa-se em vez de escrever por cima.</param>
public record AlteracaoRegraSeguro(string Codigo, decimal Valor, int? Versao = null);

/// <summary>Altera várias regras comerciais de uma vez (tudo ou nada). Com ReferenciaDocumento ficam Oficial; sem ela, Provisorio.</summary>
public record AlterarRegrasSeguroRequest(IReadOnlyList<AlteracaoRegraSeguro>? Alteracoes, string? Motivo, string? ReferenciaDocumento = null);
