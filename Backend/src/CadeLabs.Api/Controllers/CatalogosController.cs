using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

/// <summary>
/// Catálogos para o front (fecho T7): todos os enums num só pedido, com rótulo, descrição curta, corToken e ordem.
/// Público como os outros catálogos (/api/v1/{nomedoenum}); ETag e Cache-Control (If-None-Match igual → 304).
/// </summary>
[AllowAnonymous]
[ApiController]
[Route("api/v1/catalogos")]
[Tags("Enums")]
public class CatalogosController : ControllerBase
{
    private const int CacheSegundos = 3600;

    [HttpGet]
    [ProducesResponseType<CatalogosResponse>(200)]
    [ProducesResponseType(304)]
    public IActionResult Get()
    {
        var etag = CatalogosService.ETag;
        Response.Headers.ETag = etag;
        Response.Headers.CacheControl = $"public, max-age={CacheSegundos}";
        if (Request.Headers.IfNoneMatch.Any(v => v is not null && v.Split(',').Any(x => x.Trim() == etag)))
            return StatusCode(StatusCodes.Status304NotModified);
        return Ok(CatalogosService.Catalogos);
    }
}
