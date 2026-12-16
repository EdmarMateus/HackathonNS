using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

/// <summary>
/// Explicação em cadeia de um número (T5/P3b): medido → regra → parâmetros → resultado → ±10 mm → margem de erro → risco de base.
/// A explicação detalhada da apólice continua em GET /apolices/{id}/explicacao.
/// </summary>
[ApiController]
[Route("api/v1/explicacao")]
public class ExplicacaoController(IExplicacaoService service) : ControllerBase
{
    /// <param name="tipo">proposta (ou cotacao/simulacao), apolice ou evento.</param>
    /// <param name="formato">json (por omissão) ou texto (texto simples).</param>
    [Authorize(Policy = Politicas.PodeVerDadosProprios)]
    [HttpGet]
    [ProducesResponseType<ExplicacaoCadeiaResponse>(200)]
    public async Task<IActionResult> Get(string tipo, Guid id, string? formato, CancellationToken ct)
    {
        var r = await service.ExplicarAsync(tipo, id, ct);
        return string.Equals(formato, "texto", StringComparison.OrdinalIgnoreCase) ? Content(r.Texto, "text/plain; charset=utf-8") : Ok(r);
    }
}
