using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

[ApiController]
[Route("api/v1")]
public class FontesController(IFonteDadosService service) : ControllerBase
{
    /// <summary>Fontes de dados de chuva, com papel, estado e se estão activas.</summary>
    [HttpGet("fontes")]
    public async Task<ActionResult<IReadOnlyList<FonteResponse>>> List(CancellationToken ct) =>
        Ok(await service.ListAsync(ct));

    /// <summary>Activa/desactiva uma fonte e muda o estado ou o papel. Ex.: { "activa": true, "estado": "Provisoria", "motivo": "..." }.</summary>
    [HttpPut("fontes/{id:guid}/estado")]
    public async Task<ActionResult<FonteResponse>> AlterarEstado(Guid id, AlterarEstadoFonteRequest request, CancellationToken ct) =>
        Ok(await service.AlterarEstadoAsync(id, request, ct));

    /// <summary>Que fonte serve cada província, por papel e prioridade. Filtros: ?regiao=CentroSul&amp;provincia=Huila.</summary>
    [HttpGet("atribuicoes")]
    public async Task<ActionResult<IReadOnlyList<AtribuicaoFonteResponse>>> Atribuicoes(
        [FromQuery] RegiaoClimatica? regiao, [FromQuery] Provincia? provincia, CancellationToken ct) =>
        Ok(await service.ListAtribuicoesAsync(regiao, provincia, ct));
}
