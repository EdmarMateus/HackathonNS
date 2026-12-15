using System.Text.Json;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Request;

/// <summary>Fonte nova entregue no evento. Entra em Quarentena, papel Sombra, adaptador ImportadorFicheiro.</summary>
public record CriarFonteRequest(string? Codigo, string? Nome, TipoFonteDados? Tipo, Granularidade? ResolucaoTemporal,
    string? Licenca, string? Justificacao);

/// <summary>
/// Nova versão de um mapeamento (o anterior nunca muda). Config: o objecto do mapeamento (ou ConfigJson em texto).
/// Formato e Estado omitidos: ficam como na versão corrigida (Estado volta a Rascunho se não for indicado).
/// </summary>
public record CorrigirMapeamentoRequest(FormatoMapeamento? Formato, JsonElement? Config, string? ConfigJson, EstadoMapeamento? Estado, string? Motivo);

public record MotivoRequest(string? Motivo);

/// <summary>Confirma uma estação Por validar. Coordenadas e província opcionais (só se forem corrigidas).</summary>
public record ConfirmarLocalRequest(string? Motivo, double? Latitude, double? Longitude, Provincia? Provincia);

/// <summary>Alteração de um parâmetro actuarial: sobe a versão e fica na auditoria. Campos omitidos ficam como estão.</summary>
public record AlterarParametroRequest(decimal? Valor, EstadoParametro? Estado, string? Justificacao, string? Origem, string? AprovadoPor,
    string? ReferenciaDocumento, DateOnly? ValidoDe, DateOnly? ValidoAte, string? Motivo,
    OrigemParametro? OrigemTipo = null, string? Metodo = null, DateOnly? PeriodoInicio = null, DateOnly? PeriodoFim = null,
    decimal? IncertezaMin = null, decimal? IncertezaMax = null);
