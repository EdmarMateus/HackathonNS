using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Seguranca;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CadeLabs.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public class AutenticacaoController(IAutenticacaoProvider provider) : ControllerBase
{
    /// <summary>
    /// Emite um token (adaptador local de desenvolvimento; ligado só em Development/Testing por omissão).
    /// TODO(P13b): trocar pelo serviço de autenticação da organização, por configuração.
    /// </summary>
    [AllowAnonymous]
    [EnableRateLimiting(Politicas.LimitePublico)]
    [HttpPost("token")]
    public async Task<ActionResult<TokenResponse>> Token(PedidoTokenRequest pedido, CancellationToken ct) =>
        Ok(await provider.EmitirAsync(pedido, ct));
}
