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
    /// <param name="id">Id da proposta, apólice ou evento. Com tipo=cotacao (ou simulacao) e sem id: usa parcelaId, produtoId, capital e dataSementeira.</param>
    /// <param name="parcelaId">Só na cotação sem id: a parcela a cotar.</param>
    /// <param name="produtoId">Só na cotação sem id: opcional, um produto concreto (por omissão o de seca da cultura e região).</param>
    /// <param name="capital">Só na cotação sem id: opcional (por omissão área × capital por hectare).</param>
    /// <param name="dataSementeira">Só na cotação sem id: opcional (por omissão hoje).</param>
    /// <param name="formato">json (por omissão) ou texto (texto simples).</param>
    [Authorize(Policy = Politicas.PodeVerDadosProprios)]
    [HttpGet]
    [ProducesResponseType<ExplicacaoCadeiaResponse>(200)]
    public async Task<IActionResult> Get(string tipo, Guid? id, Guid? parcelaId, Guid? produtoId, decimal? capital, DateOnly? dataSementeira,
        string? formato, CancellationToken ct)
    {
        var cotacao = tipo?.Trim().ToLowerInvariant() is "cotacao" or "simulacao";
        var r = cotacao && id is null
            ? await service.ExplicarCotacaoAsync(parcelaId ?? Guid.Empty, produtoId, capital, dataSementeira, ct)
            : await service.ExplicarAsync(tipo!, id ?? Guid.Empty, ct);
        return string.Equals(formato, "texto", StringComparison.OrdinalIgnoreCase) ? Content(r.Texto, "text/plain; charset=utf-8") : Ok(r);
    }
}
