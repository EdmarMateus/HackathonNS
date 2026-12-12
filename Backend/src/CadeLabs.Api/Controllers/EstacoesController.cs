using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

[ApiController]
[Route("api/v1/estacoes")]
public class EstacoesController(IEstacaoService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EstacaoResponse>>> List(CancellationToken ct) =>
        Ok(await service.ListAsync(ct));

    /// <summary>Leituras diárias de chuva (mm) entre de e ate (AAAA-MM-DD). Por omissão, os últimos 60 dias.</summary>
    [HttpGet("{id:guid}/observacoes")]
    public async Task<ActionResult<IReadOnlyList<LeituraResponse>>> Observacoes(
        Guid id, [FromQuery] DateOnly? de, [FromQuery] DateOnly? ate, CancellationToken ct) =>
        Ok(await service.ListObservacoesAsync(id, de, ate, ct));
}
