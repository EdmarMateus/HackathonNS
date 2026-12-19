using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

/// <summary>
/// Missão de um Inspector numa parcela. O relatório é só informação: não altera decisões nem eventos de sinistro.
/// CreatedAt (BaseEntity) é a data de criação.
/// </summary>
public class Missao : BaseEntity, IComReferencia
{
    /// <summary>Referência legível (A1), atribuída na gravação; única.</summary>
    public string? Referencia { get; set; }
    /// <summary>Caso que originou a missão (A9 atribuir-missao); null nas missões criadas directamente.</summary>
    public Guid? CasoId { get; set; }
    /// <summary>Proposta que esta missão valida presencialmente; null nas outras missões.</summary>
    public Guid? PropostaId { get; set; }
    /// <summary>Objectivo da missão (B1), visível ao Inspector.</summary>
    public string? Objectivo { get; set; }
    /// <summary>Data e hora propostas para a visita (B1).</summary>
    public DateTime? DataProposta { get; set; }
    public EstadoVisita? EstadoVisita { get; set; }
    public string? MotivoVisita { get; set; }
    /// <summary>Lista de verificação da preparação (B2): JSON {item: bool}.</summary>
    public string? PreparacaoJson { get; set; }
    public DateTime? PreparacaoEm { get; set; }
    public DateTime? CheckInEm { get; set; }
    public double? CheckInLatitude { get; set; }
    public double? CheckInLongitude { get; set; }
    public double? CheckInPrecisaoM { get; set; }
    public double? CheckInDistanciaM { get; set; }
    public bool? CheckInForaDoRaio { get; set; }
    /// <summary>Último impedimento registado; limpo no check-in seguinte (o histórico fica na auditoria).</summary>
    public TipoImpedimento? ImpedimentoTipo { get; set; }
    public string? ImpedimentoDescricao { get; set; }
    public DateTime? ImpedimentoEm { get; set; }
    /// <summary>Estado do relatório v2 (B4); null enquanto não houver rascunho.</summary>
    public EstadoRelatorioMissao? EstadoRelatorio { get; set; }
    public DateTime? RelatorioAprovadoEm { get; set; }
    public string? RelatorioAprovadoPor { get; set; }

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
