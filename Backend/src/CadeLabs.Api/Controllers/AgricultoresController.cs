using Microsoft.AspNetCore.Authorization;
using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Services;
using CadeLabs.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

[Authorize(Policy = Politicas.PodeVerCarteira)]
[ApiController]
[Route("api/v1/agricultores")]
public class AgricultoresController(IAgricultorService service, ICarteiraService carteira) : ControllerBase
{
    /// <summary>
    /// Sem parâmetros: a lista antiga (array). Com q, provincia, estado (Activo|Inactivo), pagina ou tamanho (A4): página
    /// {itens, pagina, tamanho, total} com contacto mascarado, província e município, fazendas, área, apólices activas e última actividade.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PaginaNumeradaResponse<AgricultorListaItemResponse>), 200)]
    public async Task<IActionResult> List([FromQuery] string? q, [FromQuery] Provincia? provincia, [FromQuery] string? estado,
        [FromQuery] int? pagina, [FromQuery] int? tamanho, CancellationToken ct) =>
        q is null && provincia is null && estado is null && pagina is null && tamanho is null
            ? Ok(await service.ListAsync(ct))
            : Ok(await carteira.AgricultoresAsync(q, provincia, estado, pagina, tamanho, ct));

    /// <summary>Ficha (A4): os dados do agricultor e, em campos novos, fazendas e parcelas, apólices, eventos e casos.</summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<AgricultorResponse>> GetById(Guid id, CancellationToken ct) =>
        Ok(await carteira.FichaAgricultorAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<AgricultorResponse>> Create(CreateAgricultorRequest request, CancellationToken ct)
    {
        var created = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }
}