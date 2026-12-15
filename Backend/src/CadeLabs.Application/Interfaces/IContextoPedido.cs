namespace CadeLabs.Application.Interfaces;

/// <summary>Origem do pedido HTTP (IP real depois do proxy, user-agent e CorrelationId). Fora de um pedido: tudo null.</summary>
public interface IContextoPedido
{
    string? Ip { get; }
    string? UserAgent { get; }
    string? CorrelationId { get; }
}
