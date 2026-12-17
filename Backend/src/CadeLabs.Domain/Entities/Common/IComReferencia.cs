namespace CadeLabs.Domain.Entities.Common;

/// <summary>
/// Recurso com referência legível (PROP-2026-0184, AGP-2026-00482, EVT-094, PR-104, PAY-882, MS-104). A referência é atribuída na
/// gravação, com um contador por tipo e ano (tabela sequencias_referencia), e nunca muda depois.
/// </summary>
public interface IComReferencia
{
    string? Referencia { get; set; }
}
