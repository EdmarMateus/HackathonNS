using CadeLabs.Application.DTOs.Response;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Interfaces;

/// <summary>Auditoria de segurança: cada evento leva IP, user-agent e CorrelationId do pedido (IContextoPedido).</summary>
public interface IAuditoriaSegurancaService
{
    /// <summary>Junta o evento ao pedido; grava no SaveChanges seguinte. O email (se houver) é guardado mascarado.</summary>
    Task RegistarAsync(TipoEventoSeguranca tipo, Guid? utilizadorId, string? email, string detalhe, CancellationToken ct);

    /// <param name="utilizador">Id ou email da conta; um email sem conta devolve a lista vazia.</param>
    Task<IReadOnlyList<EventoSegurancaResponse>> ListAsync(TipoEventoSeguranca? tipo, string? utilizador, int limite, CancellationToken ct);
}
