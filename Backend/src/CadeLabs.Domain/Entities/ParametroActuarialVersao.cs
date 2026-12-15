using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

/// <summary>
/// Fotografia imutável de uma versão de um parâmetro actuarial. Alterar um parâmetro cria uma versão nova e nunca
/// apaga nem muda as anteriores: um cálculo antigo continua a ler a versão que usou (ver LigacaoParametro).
/// </summary>
public class ParametroActuarialVersao : BaseEntity
{
    public Guid ParametroActuarialId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public int Versao { get; set; }
    public decimal Valor { get; set; }
    public string Unidade { get; set; } = string.Empty;
    public EstadoParametro Estado { get; set; }
    public OrigemParametro? OrigemTipo { get; set; }
    public string Origem { get; set; } = string.Empty;
    public string Justificacao { get; set; } = string.Empty;
    public string? Metodo { get; set; }
    public DateOnly? PeriodoInicio { get; set; }
    public DateOnly? PeriodoFim { get; set; }
    public decimal? IncertezaMin { get; set; }
    public decimal? IncertezaMax { get; set; }
    public DateOnly ValidoDe { get; set; }
    public DateOnly? ValidoAte { get; set; }
    public string? AprovadoPor { get; set; }
    public string? ReferenciaDocumento { get; set; }
    /// <summary>Porque se criou esta versão ("valor inicial" na primeira).</summary>
    public string Motivo { get; set; } = string.Empty;
    public string CriadaPor { get; set; } = string.Empty;
}
