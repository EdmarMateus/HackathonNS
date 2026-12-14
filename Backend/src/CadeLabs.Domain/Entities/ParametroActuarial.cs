using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

/// <summary>
/// Número que afecta prémio, limite, indemnização ou decisão (regra 11). Nenhum destes números vive no código:
/// se faltar, o cálculo falha com PARAMETRO_EM_FALTA. Código único; uma alteração sobe a versão e fica na auditoria.
/// O P3a estende esta entidade (incerteza, método, período) sem a recriar nem mudar os estados.
/// </summary>
public class ParametroActuarial : BaseEntity
{
    public string Codigo { get; set; } = string.Empty;
    public string Descricao { get; set; } = string.Empty;
    public decimal Valor { get; set; }
    /// <summary>Ex.: "mm", "%", "pêntadas", "adimensional".</summary>
    public string Unidade { get; set; } = string.Empty;
    public EscopoParametro Escopo { get; set; } = EscopoParametro.Global;
    /// <summary>
    /// Nulo no escopo global. Produto: o Id do produto (texto). Região: o código da região (ex.: "CentroSul").
    /// Texto para servir os dois casos sem tabelas diferentes.
    /// </summary>
    public string? EscopoId { get; set; }
    public EstadoParametro Estado { get; set; } = EstadoParametro.Ilustrativo;
    /// <summary>De onde vem o valor (ex.: "Proposta CADE Labs, P1d", "Tabela NOSSA 2026").</summary>
    public string Origem { get; set; } = string.Empty;
    public string Justificacao { get; set; } = string.Empty;
    public int Versao { get; set; } = 1;
    public DateOnly ValidoDe { get; set; }
    /// <summary>Nulo: sem fim.</summary>
    public DateOnly? ValidoAte { get; set; }
    /// <summary>Quem aprovou (texto livre até ao P13). Nulo enquanto não for aprovado.</summary>
    public string? AprovadoPor { get; set; }
    public string? ReferenciaDocumento { get; set; }
    /// <summary>Por preencher no P3a.</summary>
    public decimal? Incerteza { get; set; }
    /// <summary>Por preencher no P3a.</summary>
    public string? Metodo { get; set; }
    /// <summary>Por preencher no P3a.</summary>
    public DateOnly? PeriodoInicio { get; set; }
    /// <summary>Por preencher no P3a.</summary>
    public DateOnly? PeriodoFim { get; set; }
}
