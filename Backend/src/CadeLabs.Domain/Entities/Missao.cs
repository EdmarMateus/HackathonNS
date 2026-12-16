using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

/// <summary>
/// Missão de um Inspector numa parcela. O relatório é só informação: não altera decisões nem eventos de sinistro.
/// CreatedAt (BaseEntity) é a data de criação.
/// </summary>
public class Missao : BaseEntity
{
    public TipoMissao Tipo { get; set; }
    public EstadoMissao Estado { get; set; } = EstadoMissao.Atribuida;
    public Guid ParcelaId { get; set; }
    public Guid? EventoSinistroId { get; set; }
    /// <summary>Utilizador com perfil Inspector.</summary>
    public Guid InspectorId { get; set; }
    /// <summary>Utilizador que criou (null quando o pedido não traz utilizador, ex.: X-Demo-Perfil sem X-Demo-Utilizador).</summary>
    public Guid? CriadaPorId { get; set; }
    public DateOnly DataLimite { get; set; }
    public string Instrucoes { get; set; } = string.Empty;
    public string? Relatorio { get; set; }
    public double? RelatorioLatitude { get; set; }
    public double? RelatorioLongitude { get; set; }
    public DateTime? IniciadaEm { get; set; }
    public DateTime? ConcluidaEm { get; set; }
    public string? MotivoCancelamento { get; set; }
}
