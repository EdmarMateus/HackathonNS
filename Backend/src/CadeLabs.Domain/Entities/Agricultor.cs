using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

/// <summary>Cliente. A conta de pagamento (Anexo A.6) recebe as indemnizações; a validação é simulada.</summary>
public class Agricultor : BaseEntity
{
    public string Nome { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Nif { get; set; } = string.Empty;
    public string? Telefone { get; set; }
    public TipoContaPagamento? ContaTipo { get; set; }
    /// <summary>IBAN (AO06…) ou telemóvel do Multicaixa Express, sem espaços.</summary>
    public string? ContaNumero { get; set; }
    public DateTime? ContaValidadaEm { get; set; }
}