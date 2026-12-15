using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

/// <summary>
/// Número que afecta prémio, limite, indemnização ou decisão (regra 11). Nenhum destes números vive no código:
/// se faltar, o cálculo falha com PARAMETRO_EM_FALTA. Código único; uma alteração sobe a versão e fica na auditoria.
/// O P3a estendeu esta entidade (tipo de origem, incerteza, método, período, intervalo admissível) sem a recriar nem mudar os estados.
/// Cada versão fica em ParametroActuarialVersao; quem usou que versão fica em LigacaoParametro.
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
    /// <summary>Antigo campo de incerteza simétrica (±). Não usado: o P3a passou a usar IncertezaMin e IncertezaMax.</summary>
    public decimal? Incerteza { get; set; }
    /// <summary>Método de determinação (ex.: "percentil 20 da série CHIRPS 1991–2020, backtest por região"). Obrigatório em Calibrado.</summary>
    public string? Metodo { get; set; }
    /// <summary>Início do período dos dados usados para determinar o valor. Obrigatório em Calibrado.</summary>
    public DateOnly? PeriodoInicio { get; set; }
    /// <summary>Fim do período dos dados usados para determinar o valor. Obrigatório em Calibrado.</summary>
    public DateOnly? PeriodoFim { get; set; }

    /// <summary>Quem forneceu o valor. Nulo nos parâmetros criados antes do P3a (o texto livre fica em Origem).</summary>
    public OrigemParametro? OrigemTipo { get; set; }
    /// <summary>Limite inferior da incerteza do valor, na mesma unidade. Nulo: por medir.</summary>
    public decimal? IncertezaMin { get; set; }
    /// <summary>Limite superior da incerteza do valor, na mesma unidade. Nulo: por medir.</summary>
    public decimal? IncertezaMax { get; set; }
    /// <summary>Menor valor aceite (importação e alteração). Nulo: sem limite.</summary>
    public decimal? ValorMin { get; set; }
    /// <summary>Maior valor aceite (importação e alteração). Nulo: sem limite.</summary>
    public decimal? ValorMax { get; set; }
}
