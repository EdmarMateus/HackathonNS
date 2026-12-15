using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

/// <summary>
/// Registo imutável de um evento de segurança: quem (conta afectada e actor), quando, de onde (IP, user-agent) e o
/// CorrelationId do pedido. Nunca guarda palavras-passe nem tokens; o email só mascarado.
/// </summary>
public class EventoSeguranca : BaseEntity
{
    public DateTime Em { get; set; }
    public TipoEventoSeguranca Tipo { get; set; }
    /// <summary>Conta afectada; null quando o email não tem conta (entrada falhada).</summary>
    public Guid? UtilizadorId { get; set; }
    /// <summary>Email mascarado (ex.: j***@nossa.ao), para as tentativas sem conta.</summary>
    public string? EmailMascarado { get; set; }
    /// <summary>Quem fez o pedido (nome do actor); "Anónimo" nos endpoints públicos.</summary>
    public string Actor { get; set; } = string.Empty;
    public string? Ip { get; set; }
    public string? UserAgent { get; set; }
    public string? CorrelationId { get; set; }
    public string Detalhe { get; set; } = string.Empty;
}
