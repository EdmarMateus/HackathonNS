using System.ComponentModel;

namespace CadeLabs.Domain.Enums;

/// <summary>Onde o cliente recebe as indemnizações (Anexo A.6).</summary>
public enum TipoContaPagamento
{
    [Description("IBAN")] Iban = 1,
    [Description("Multicaixa Express")] MulticaixaExpress = 2
}
