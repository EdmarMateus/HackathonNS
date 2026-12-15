using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Seguranca;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.RateLimiting;

namespace CadeLabs.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public class AutenticacaoController(IContaService contas) : ControllerBase
{
    /// <summary>Registo público: cria sempre um Cliente e cria ou liga o agricultor (email e NIF iguais, sem conta).</summary>
    [AllowAnonymous]
    [EnableRateLimiting(Politicas.LimitePublico)]
    [HttpPost("registar")]
    public async Task<ActionResult<UtilizadorResponse>> Registar(RegistarClienteRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await contas.RegistarClienteAsync(request, ct));

    /// <summary>Erro sempre CREDENCIAIS_INVALIDAS (401), igual para email inexistente e palavra-passe errada.</summary>
    [AllowAnonymous]
    [EnableRateLimiting(Politicas.LimitePublico)]
    [HttpPost("entrar")]
    public async Task<ActionResult<SessaoResponse>> Entrar(EntrarRequest request, CancellationToken ct) =>
        Ok(await contas.EntrarAsync(request, ct));

    /// <summary>Troca o refresh token por um access token novo e um refresh novo (o apresentado deixa de valer).</summary>
    [AllowAnonymous]
    [EnableRateLimiting(Politicas.LimitePublico)]
    [HttpPost("renovar")]
    public async Task<ActionResult<SessaoResponse>> Renovar(RenovarRequest request, CancellationToken ct) =>
        Ok(await contas.RenovarAsync(request, ct));

    /// <summary>Revoga a sessão do access token e/ou a do refresh token enviado. Responde sempre 204.</summary>
    [AllowAnonymous]
    [HttpPost("sair")]
    public async Task<IActionResult> Sair([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] SairRequest? request, CancellationToken ct)
    {
        await contas.SairAsync(request, ct);
        return NoContent();
    }

    /// <summary>Roda a chave de assinatura: a actual passa a anterior (continua a validar) e entra uma nova. Só o Gestor.</summary>
    [Authorize(Policy = Politicas.PodeGerirUtilizadores)]
    [HttpPost("chaves/rodar")]
    public async Task<ActionResult<object>> RodarChave([FromServices] RotacaoChaveAssinatura rotacao, CancellationToken ct) =>
        Ok(new { kid = await rotacao.RodarAsync(ct) });

    /// <summary>Perfil, políticas que o perfil satisfaz e agricultorId.</summary>
    [Authorize]
    [HttpGet("eu")]
    public async Task<ActionResult<EuResponse>> Eu(CancellationToken ct) => Ok(await contas.EuAsync(ct));

    [Authorize]
    [HttpPost("alterar-palavra-passe")]
    public async Task<IActionResult> AlterarPalavraPasse(AlterarPalavraPasseRequest request, CancellationToken ct)
    {
        await contas.AlterarPalavraPasseAsync(request, ct);
        return NoContent();
    }

    /// <summary>
    /// Emissor local do P13 (token para qualquer perfil, sem conta): só com Autenticacao:Demo:Activo.
    /// TODO(P13b): adaptador da organização atrás de IAutenticacaoProvider quando a NOSSA enviar a especificação.
    /// </summary>
    [AllowAnonymous]
    [EnableRateLimiting(Politicas.LimitePublico)]
    [HttpPost("token")]
    public async Task<ActionResult<TokenResponse>> Token(PedidoTokenRequest pedido, [FromServices] IAutenticacaoProvider provider, CancellationToken ct) =>
        Ok(await provider.EmitirAsync(pedido, ct));
}
