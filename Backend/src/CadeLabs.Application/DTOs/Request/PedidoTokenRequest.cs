using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Request;

/// <summary>Pedido de token ao emissor local de desenvolvimento. Senha só é exigida se o emissor tiver uma configurada.</summary>
public record PedidoTokenRequest(string Utilizador, PerfilUtilizador Perfil, Guid? AgricultorId, string? Senha);
