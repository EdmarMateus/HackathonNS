using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;

namespace CadeLabs.Application.Seguranca;

/// <summary>
/// Emite tokens para quem se autentica. Hoje: adaptador local de desenvolvimento (JWT assinado pela API).
/// TODO(P13b): adaptador dos serviços de autenticação da organização, escolhido por configuração.
/// </summary>
public interface IAutenticacaoProvider
{
    Task<TokenResponse> EmitirAsync(PedidoTokenRequest pedido, CancellationToken ct);
}
