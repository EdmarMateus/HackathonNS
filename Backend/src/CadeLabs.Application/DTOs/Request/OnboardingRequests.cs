using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Request;

/// <summary>Alteração de um parâmetro actuarial: sobe a versão e fica na auditoria. Campos omitidos ficam como estão.</summary>
public record AlterarParametroRequest(decimal? Valor, EstadoParametro? Estado, string? Justificacao, string? Origem, string? AprovadoPor,
    string? ReferenciaDocumento, DateOnly? ValidoDe, DateOnly? ValidoAte, string? Motivo,
    OrigemParametro? OrigemTipo = null, string? Metodo = null, DateOnly? PeriodoInicio = null, DateOnly? PeriodoFim = null,
    decimal? IncertezaMin = null, decimal? IncertezaMax = null);
